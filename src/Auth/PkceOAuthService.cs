// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using BeeperForCommandPalette.Api;

namespace BeeperForCommandPalette.Auth;

// Implements OAuth 2.0 Authorization Code flow with PKCE against the local Beeper
// Desktop API. Uses a fixed public client id (matching the proven Raycast approach,
// which performs no dynamic client registration) and an ephemeral loopback TCP
// listener to capture the redirect.
internal sealed partial class PkceOAuthService : IDisposable
{
    private const string FallbackClientId = "beeper-command-palette";
    private const string ClientName = "Beeper for Command Palette";
    private const string Scope = "read write";

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };

    private readonly TokenStore _store;
    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private readonly object _tokenGate = new();
    private TokenSet? _tokens;
    private int _authGeneration;

    public PkceOAuthService(TokenStore store)
    {
        _store = store;
        _tokens = store.Load();
    }

    public void Dispose() => _refreshLock.Dispose();

    public bool IsSignedIn(string baseUrl)
    {
        var t = _tokens;
        return t is not null
            && !string.IsNullOrEmpty(t.AccessToken)
            && string.Equals(t.BaseUrl, baseUrl, StringComparison.OrdinalIgnoreCase);
    }

    public void SignOut()
    {
        lock (_tokenGate)
        {
            _authGeneration++;
            _tokens = null;
            _store.Clear();
        }
    }

    // Returns a usable access token, refreshing when expired. Throws a
    // BeeperApiException flagged Unauthorized when the user must (re-)authenticate.
    public async Task<string> GetAccessTokenAsync(string baseUrl, CancellationToken ct)
    {
        var t = _tokens;
        if (t is null || string.IsNullOrEmpty(t.AccessToken) ||
            !string.Equals(t.BaseUrl, baseUrl, StringComparison.OrdinalIgnoreCase))
        {
            throw new BeeperApiException("Not signed in to Beeper.", unauthorized: true);
        }

        var nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (t.ExpiresAtUnix != 0 && nowUnix >= t.ExpiresAtUnix && !string.IsNullOrEmpty(t.RefreshToken))
        {
            await RefreshAsync(baseUrl, ct).ConfigureAwait(false);
            t = _tokens;
            if (t is null || string.IsNullOrEmpty(t.AccessToken))
            {
                throw new BeeperApiException("Session expired. Please sign in again.", unauthorized: true);
            }
        }

        return t.AccessToken!;
    }

    // Forces a refresh using the stored refresh token. Clears tokens on failure.
    public async Task RefreshAsync(string baseUrl, CancellationToken ct)
    {
        await _refreshLock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            int generation;
            TokenSet? t;
            lock (_tokenGate)
            {
                generation = _authGeneration;
                t = _tokens;
            }

            if (t is null || string.IsNullOrEmpty(t.RefreshToken))
            {
                throw new BeeperApiException("Not signed in to Beeper.", unauthorized: true);
            }

            var metadata = await DiscoverAsync(baseUrl, ct).ConfigureAwait(false);
            var clientId = string.IsNullOrEmpty(t.ClientId) ? FallbackClientId : t.ClientId!;
            var form = new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["refresh_token"] = t.RefreshToken!,
                ["client_id"] = clientId,
            };

            var token = await PostTokenAsync(metadata.TokenEndpoint!, form, ct).ConfigureAwait(false);
            if (token is null || string.IsNullOrEmpty(token.AccessToken))
            {
                SignOut();
                throw new BeeperApiException("Session expired. Please sign in again.", unauthorized: true);
            }

            StoreToken(token, baseUrl, clientId, t.RefreshToken, generation);
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    // Runs the full interactive sign-in: opens the browser, captures the redirect,
    // and exchanges the authorization code for tokens.
    public async Task SignInAsync(string baseUrl, CancellationToken ct)
    {
        int generation;
        lock (_tokenGate)
        {
            generation = _authGeneration;
        }

        var metadata = await DiscoverAsync(baseUrl, ct).ConfigureAwait(false);

        var verifier = GenerateCodeVerifier();
        var challenge = ComputeCodeChallenge(verifier);
        var state = GenerateCodeVerifier();

        using var listener = new LoopbackRedirectListener();
        var redirectUri = listener.Start();

        // Prefer dynamic client registration (RFC 7591) when the server advertises
        // it (Beeper's MCP-compatible OAuth does), registering this exact loopback
        // redirect URI. Fall back to a fixed public client id otherwise.
        var clientId = await ResolveClientIdAsync(metadata, redirectUri, ct).ConfigureAwait(false);

        var authorizeUrl = BuildAuthorizeUrl(metadata.AuthorizationEndpoint!, clientId, redirectUri, state, challenge);
        OpenBrowser(authorizeUrl);

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(TimeSpan.FromMinutes(3));

        var (code, returnedState, error) = await listener.WaitForCodeAsync(timeoutCts.Token).ConfigureAwait(false);

        if (!string.IsNullOrEmpty(error))
        {
            throw new BeeperApiException($"Authorization failed: {error}");
        }

        if (string.IsNullOrEmpty(code) || !string.Equals(returnedState, state, StringComparison.Ordinal))
        {
            throw new BeeperApiException("Authorization failed: invalid response from Beeper.");
        }

        var form = new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["code"] = code!,
            ["redirect_uri"] = redirectUri,
            ["client_id"] = clientId,
            ["code_verifier"] = verifier,
        };

        var token = await PostTokenAsync(metadata.TokenEndpoint!, form, ct).ConfigureAwait(false);
        if (token is null || string.IsNullOrEmpty(token.AccessToken))
        {
            var detail = token?.ErrorDescription ?? token?.Error ?? "no access token returned";
            throw new BeeperApiException($"Authorization failed: {detail}");
        }

        StoreToken(token, baseUrl, clientId, token.RefreshToken, generation);
    }

    // Registers a public PKCE client for the given loopback redirect URI, returning
    // the issued client id. Falls back to the fixed client id if the server does not
    // support dynamic client registration or registration fails.
    private static async Task<string> ResolveClientIdAsync(
        OAuthServerMetadata metadata, string redirectUri, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(metadata.RegistrationEndpoint))
        {
            return FallbackClientId;
        }

        try
        {
            var request = new ClientRegistrationRequest
            {
                ClientName = ClientName,
                RedirectUris = new List<string> { redirectUri },
                GrantTypes = new List<string> { "authorization_code", "refresh_token" },
                ResponseTypes = new List<string> { "code" },
                TokenEndpointAuthMethod = "none",
                Scope = Scope,
            };

            var json = JsonSerializer.Serialize(request, AuthJsonContext.Default.ClientRegistrationRequest);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");
            using var resp = await Http.PostAsync(metadata.RegistrationEndpoint, content, ct).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                return FallbackClientId;
            }

            await using var stream = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
            var registration = await JsonSerializer.DeserializeAsync(
                stream, AuthJsonContext.Default.ClientRegistrationResponse, ct).ConfigureAwait(false);

            return string.IsNullOrEmpty(registration?.ClientId) ? FallbackClientId : registration!.ClientId!;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return FallbackClientId;
        }
    }

    private void StoreToken(TokenResponse token, string baseUrl, string clientId, string? fallbackRefresh, int generation)
    {
        var expiresAt = token.ExpiresIn.HasValue && token.ExpiresIn.Value > 0
            ? DateTimeOffset.UtcNow.ToUnixTimeSeconds() + token.ExpiresIn.Value - 60
            : 0;

        var set = new TokenSet
        {
            AccessToken = token.AccessToken,
            RefreshToken = string.IsNullOrEmpty(token.RefreshToken) ? fallbackRefresh : token.RefreshToken,
            ExpiresAtUnix = expiresAt,
            BaseUrl = baseUrl,
            ClientId = clientId,
        };

        lock (_tokenGate)
        {
            if (_authGeneration != generation)
            {
                // A sign-out happened while this token was being obtained; discard it.
                return;
            }

            _tokens = set;
            _store.Save(set);
        }
    }

    private static async Task<OAuthServerMetadata> DiscoverAsync(string baseUrl, CancellationToken ct)
    {
        var trimmed = baseUrl.TrimEnd('/');
        var fallback = new OAuthServerMetadata
        {
            AuthorizationEndpoint = trimmed + "/oauth/authorize",
            TokenEndpoint = trimmed + "/oauth/token",
        };

        try
        {
            using var resp = await Http.GetAsync(
                trimmed + "/.well-known/oauth-authorization-server", ct).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                return fallback;
            }

            await using var stream = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
            var meta = await JsonSerializer.DeserializeAsync(
                stream, AuthJsonContext.Default.OAuthServerMetadata, ct).ConfigureAwait(false);

            if (meta is null || string.IsNullOrEmpty(meta.AuthorizationEndpoint) || string.IsNullOrEmpty(meta.TokenEndpoint))
            {
                return fallback;
            }

            return meta;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return fallback;
        }
    }

    private static async Task<TokenResponse?> PostTokenAsync(
        string tokenEndpoint, Dictionary<string, string> form, CancellationToken ct)
    {
        try
        {
            using var content = new FormUrlEncodedContent(form);
            using var resp = await Http.PostAsync(tokenEndpoint, content, ct).ConfigureAwait(false);
            await using var stream = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
            return await JsonSerializer.DeserializeAsync(
                stream, AuthJsonContext.Default.TokenResponse, ct).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException || (ex is TaskCanceledException && !ct.IsCancellationRequested))
        {
            throw new BeeperApiException(
                "Cannot reach Beeper Desktop. Make sure it is running and the Desktop API is enabled.",
                notConnected: true);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string BuildAuthorizeUrl(string endpoint, string clientId, string redirectUri, string state, string challenge)
    {
        var query = new StringBuilder(endpoint);
        query.Append(endpoint.Contains('?') ? '&' : '?');
        query.Append("response_type=code");
        query.Append("&client_id=").Append(Uri.EscapeDataString(clientId));
        query.Append("&redirect_uri=").Append(Uri.EscapeDataString(redirectUri));
        query.Append("&scope=").Append(Uri.EscapeDataString(Scope));
        query.Append("&state=").Append(Uri.EscapeDataString(state));
        query.Append("&code_challenge=").Append(Uri.EscapeDataString(challenge));
        query.Append("&code_challenge_method=S256");
        return query.ToString();
    }

    private static void OpenBrowser(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true,
            });
        }
        catch (Exception)
        {
            // If the browser cannot be launched the loopback wait will time out and
            // surface a friendly error to the user.
        }
    }

    private static string GenerateCodeVerifier()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Base64UrlEncode(bytes);
    }

    private static string ComputeCodeChallenge(string verifier)
    {
        var hash = SHA256.HashData(Encoding.ASCII.GetBytes(verifier));
        return Base64UrlEncode(hash);
    }

    private static string Base64UrlEncode(byte[] bytes)
    {
        return Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }
}

// Minimal single-shot loopback redirect capture using a raw TCP socket on an
// ephemeral port. A raw socket avoids the URL-ACL reservation that HttpListener
// requires for non-elevated processes.
internal sealed partial class LoopbackRedirectListener : IDisposable
{
    private TcpListener? _listener;

    public string Start()
    {
        _listener = new TcpListener(IPAddress.Loopback, 0);
        _listener.Start();
        var port = ((IPEndPoint)_listener.LocalEndpoint).Port;
        return $"http://127.0.0.1:{port}/";
    }

    public async Task<(string? Code, string? State, string? Error)> WaitForCodeAsync(CancellationToken ct)
    {
        if (_listener is null)
        {
            throw new InvalidOperationException("Listener not started.");
        }

        while (true)
        {
            ct.ThrowIfCancellationRequested();

            using var client = await _listener.AcceptTcpClientAsync(ct).ConfigureAwait(false);

            try
            {
                // Bound each connection independently so an idle or half-open client
                // (e.g., a browser preconnect) cannot consume the whole sign-in window.
                using var connectionCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                connectionCts.CancelAfter(TimeSpan.FromSeconds(10));
                using var stream = client.GetStream();

                var requestLine = await ReadRequestLineAsync(stream, connectionCts.Token).ConfigureAwait(false);
                if (requestLine is null)
                {
                    continue;
                }

                var path = ExtractPath(requestLine);
                var queryIndex = path.IndexOf('?');
                if (queryIndex < 0)
                {
                    // Stray request (e.g., favicon). Acknowledge and keep waiting.
                    await WriteResponseAsync(stream, "You can close this window.", connectionCts.Token).ConfigureAwait(false);
                    continue;
                }

                var query = ParseQuery(path[(queryIndex + 1)..]);
                query.TryGetValue("code", out var code);
                query.TryGetValue("state", out var state);
                query.TryGetValue("error", out var error);

                var message = string.IsNullOrEmpty(error)
                    ? "Beeper sign-in complete. You can close this window and return to Command Palette."
                    : "Beeper sign-in failed. You can close this window and return to Command Palette.";
                await WriteResponseAsync(stream, message, connectionCts.Token).ConfigureAwait(false);

                if (!string.IsNullOrEmpty(code) || !string.IsNullOrEmpty(error))
                {
                    return (code, state, error);
                }
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                // This connection timed out; keep listening for the real redirect.
            }
            catch (System.IO.IOException)
            {
                // Connection dropped before we could read it; keep waiting.
            }
        }
    }

    // Reads from the socket until the HTTP request line (up to the first newline) is
    // available, tolerating data that arrives across multiple packets. Returns null
    // for an idle or closed connection.
    private static async Task<string?> ReadRequestLineAsync(NetworkStream stream, CancellationToken ct)
    {
        const int MaxBytes = 16384;
        var buffer = new byte[4096];
        var builder = new StringBuilder();

        while (builder.Length < MaxBytes)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), ct).ConfigureAwait(false);
            if (read == 0)
            {
                break;
            }

            builder.Append(Encoding.ASCII.GetString(buffer, 0, read));
            var text = builder.ToString();
            var newline = text.IndexOf('\n');
            if (newline >= 0)
            {
                return text[..newline].Trim();
            }
        }

        return null;
    }

    private static string ExtractPath(string requestLine)
    {
        // Format: GET /?code=...&state=... HTTP/1.1
        var parts = requestLine.Split(' ');
        return parts.Length >= 2 ? parts[1] : "/";
    }

    public void Dispose()
    {
        try
        {
            _listener?.Stop();
        }
        catch (Exception)
        {
            // Ignore.
        }
    }

    private static Dictionary<string, string> ParseQuery(string query)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var eq = pair.IndexOf('=');
            if (eq < 0)
            {
                result[Decode(pair)] = string.Empty;
            }
            else
            {
                result[Decode(pair[..eq])] = Decode(pair[(eq + 1)..]);
            }
        }

        return result;

        // In a URL query, '+' encodes a space; decode it before percent-unescaping.
        static string Decode(string value) => Uri.UnescapeDataString(value.Replace('+', ' '));
    }

    private static async Task WriteResponseAsync(NetworkStream stream, string message, CancellationToken ct)
    {
        var html = $"<!DOCTYPE html><html><head><meta charset=\"utf-8\"><title>Beeper</title></head>" +
                   $"<body style=\"font-family:sans-serif;padding:2rem\"><h2>{message}</h2></body></html>";
        var body = Encoding.UTF8.GetBytes(html);
        var header = Encoding.ASCII.GetBytes(
            "HTTP/1.1 200 OK\r\n" +
            "Content-Type: text/html; charset=utf-8\r\n" +
            $"Content-Length: {body.Length}\r\n" +
            "Connection: close\r\n\r\n");

        await stream.WriteAsync(header, ct).ConfigureAwait(false);
        await stream.WriteAsync(body, ct).ConfigureAwait(false);
        await stream.FlushAsync(ct).ConfigureAwait(false);
    }
}
