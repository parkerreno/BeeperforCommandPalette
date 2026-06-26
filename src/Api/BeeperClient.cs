// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using System.Threading;
using System.Threading.Tasks;
using BeeperForCommandPalette.Auth;
using BeeperForCommandPalette.Settings;

namespace BeeperForCommandPalette.Api;

// Typed HTTP wrapper over the local Beeper Desktop REST API. Adds bearer auth,
// transparent token refresh on 401, and maps transport/HTTP failures to
// BeeperApiException so the UI can present friendly states.
internal sealed class BeeperClient
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(20) };

    private readonly SettingsManager _settings;
    private readonly PkceOAuthService _oauth;

    public BeeperClient(SettingsManager settings, PkceOAuthService oauth)
    {
        _settings = settings;
        _oauth = oauth;
    }

    public string BaseUrl => _settings.BaseUrl;

    public bool IsSignedIn => _oauth.IsSignedIn(BaseUrl);

    public Task SignInAsync(CancellationToken ct) => _oauth.SignInAsync(BaseUrl, ct);

    public void SignOut() => _oauth.SignOut();

    // ---- Connection / discovery ----

    public Task<InfoResponse> GetInfoAsync(CancellationToken ct) =>
        RequestJsonAsync(HttpMethod.Get, "/v1/info", BeeperJsonContext.Default.InfoResponse, null, ct);

    // ---- Accounts & contacts ----

    public Task<List<BeeperAccount>> ListAccountsAsync(CancellationToken ct) =>
        RequestJsonAsync(HttpMethod.Get, "/v1/accounts", BeeperJsonContext.Default.ListBeeperAccount, null, ct);

    public async Task<List<BeeperUser>> SearchContactsAsync(string accountId, string query, CancellationToken ct)
    {
        var qs = new QueryBuilder().Add("query", query).Build();
        var path = $"/v1/accounts/{Uri.EscapeDataString(accountId)}/contacts{qs}";
        var response = await RequestJsonAsync(
            HttpMethod.Get, path, BeeperJsonContext.Default.ContactSearchResponse, null, ct).ConfigureAwait(false);
        return response.Items;
    }

    // ---- Chats ----

    public Task<CursorResponse<BeeperChat>> SearchChatsAsync(
        string? query,
        string inbox = "primary",
        bool? unreadOnly = null,
        string? type = null,
        bool? includeMuted = null,
        int? limit = null,
        CancellationToken ct = default)
    {
        var qs = new QueryBuilder()
            .Add("query", query)
            .Add("inbox", inbox)
            .AddBool("unreadOnly", unreadOnly)
            .Add("type", type)
            .AddBool("includeMuted", includeMuted)
            .AddInt("limit", limit)
            .Build();

        return RequestJsonAsync(
            HttpMethod.Get, "/v1/chats/search" + qs, BeeperJsonContext.Default.CursorResponseBeeperChat, null, ct);
    }

    public Task<BeeperChat> GetChatAsync(string chatId, CancellationToken ct)
    {
        var path = $"/v1/chats/{Uri.EscapeDataString(chatId)}";
        return RequestJsonAsync(HttpMethod.Get, path, BeeperJsonContext.Default.BeeperChat, null, ct);
    }

    public Task<BeeperChat> CreateChatAsync(CreateChatBody body, CancellationToken ct) =>
        RequestJsonAsync(
            HttpMethod.Post,
            "/v1/chats",
            BeeperJsonContext.Default.BeeperChat,
            JsonBody(body, BeeperJsonContext.Default.CreateChatBody),
            ct);

    // Resolves a contact and opens (or reuses) a direct chat with them.
    public Task<BeeperChat> StartChatAsync(string accountId, string userId, CancellationToken ct)
    {
        var body = new ChatStartBody
        {
            AccountID = accountId,
            User = new ChatStartUser { Id = userId },
        };
        return RequestJsonAsync(
            HttpMethod.Post,
            "/v1/chats/start",
            BeeperJsonContext.Default.BeeperChat,
            JsonBody(body, BeeperJsonContext.Default.ChatStartBody),
            ct);
    }

    public Task ArchiveChatAsync(string chatId, bool archived, CancellationToken ct)
    {
        var path = $"/v1/chats/{Uri.EscapeDataString(chatId)}/archive";
        return SendNoContentAsync(
            HttpMethod.Post, path, JsonBody(new ArchiveBody { Archived = archived }, BeeperJsonContext.Default.ArchiveBody), ct);
    }

    public Task MarkReadAsync(string chatId, CancellationToken ct)
    {
        var path = $"/v1/chats/{Uri.EscapeDataString(chatId)}/read";
        return SendNoContentAsync(HttpMethod.Post, path, EmptyJsonBody, ct);
    }

    public Task MarkUnreadAsync(string chatId, CancellationToken ct)
    {
        var path = $"/v1/chats/{Uri.EscapeDataString(chatId)}/unread";
        return SendNoContentAsync(HttpMethod.Post, path, EmptyJsonBody, ct);
    }

    // ---- Reminders ----

    public Task CreateReminderAsync(string chatId, DateTimeOffset remindAt, bool dismissOnIncomingMessage, CancellationToken ct)
    {
        var path = $"/v1/chats/{Uri.EscapeDataString(chatId)}/reminders";
        var body = new ReminderBody
        {
            Reminder = new ReminderConfig
            {
                RemindAt = remindAt.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.fffZ", System.Globalization.CultureInfo.InvariantCulture),
                DismissOnIncomingMessage = dismissOnIncomingMessage ? true : null,
            },
        };
        return SendNoContentAsync(HttpMethod.Post, path, JsonBody(body, BeeperJsonContext.Default.ReminderBody), ct);
    }

    public Task DeleteReminderAsync(string chatId, CancellationToken ct)
    {
        var path = $"/v1/chats/{Uri.EscapeDataString(chatId)}/reminders";
        return SendNoContentAsync(HttpMethod.Delete, path, null, ct);
    }

    // ---- Messages ----

    public Task<CursorResponse<BeeperMessage>> ListChatMessagesAsync(string chatId, int? limit, CancellationToken ct)
    {
        var qs = new QueryBuilder().AddInt("limit", limit).Build();
        var path = $"/v1/chats/{Uri.EscapeDataString(chatId)}/messages{qs}";
        return RequestJsonAsync(HttpMethod.Get, path, BeeperJsonContext.Default.CursorResponseBeeperMessage, null, ct);
    }

    public Task<CursorResponse<BeeperMessage>> SearchMessagesAsync(
        string? query,
        string? sender = null,
        IReadOnlyList<string>? mediaTypes = null,
        string? dateAfter = null,
        string? dateBefore = null,
        int? limit = null,
        CancellationToken ct = default)
    {
        var qb = new QueryBuilder()
            .Add("query", query)
            .Add("sender", sender)
            .Add("dateAfter", dateAfter)
            .Add("dateBefore", dateBefore)
            .AddInt("limit", limit);

        if (mediaTypes is not null)
        {
            foreach (var media in mediaTypes)
            {
                qb.Add("mediaTypes", media);
            }
        }

        return RequestJsonAsync(
            HttpMethod.Get, "/v1/messages/search" + qb.Build(), BeeperJsonContext.Default.CursorResponseBeeperMessage, null, ct);
    }

    public Task<MessageSendResponse> SendMessageAsync(string chatId, SendMessageBody body, CancellationToken ct)
    {
        var path = $"/v1/chats/{Uri.EscapeDataString(chatId)}/messages";
        return RequestJsonAsync(
            HttpMethod.Post, path, BeeperJsonContext.Default.MessageSendResponse, JsonBody(body, BeeperJsonContext.Default.SendMessageBody), ct);
    }

    public Task EditMessageAsync(string chatId, string messageId, string text, CancellationToken ct)
    {
        var path = $"/v1/chats/{Uri.EscapeDataString(chatId)}/messages/{Uri.EscapeDataString(messageId)}";
        return SendNoContentAsync(
            HttpMethod.Put, path, JsonBody(new EditMessageBody { Text = text }, BeeperJsonContext.Default.EditMessageBody), ct);
    }

    public Task DeleteMessageAsync(string chatId, string messageId, CancellationToken ct)
    {
        var path = $"/v1/chats/{Uri.EscapeDataString(chatId)}/messages/{Uri.EscapeDataString(messageId)}";
        return SendNoContentAsync(HttpMethod.Delete, path, null, ct);
    }

    // ---- Reactions ----

    public Task AddReactionAsync(string chatId, string messageId, string reactionKey, CancellationToken ct)
    {
        var path = $"/v1/chats/{Uri.EscapeDataString(chatId)}/messages/{Uri.EscapeDataString(messageId)}/reactions";
        return SendNoContentAsync(
            HttpMethod.Post, path, JsonBody(new AddReactionBody { ReactionKey = reactionKey }, BeeperJsonContext.Default.AddReactionBody), ct);
    }

    public Task RemoveReactionAsync(string chatId, string messageId, string reactionKey, CancellationToken ct)
    {
        var path = $"/v1/chats/{Uri.EscapeDataString(chatId)}/messages/{Uri.EscapeDataString(messageId)}/reactions/{Uri.EscapeDataString(reactionKey)}";
        return SendNoContentAsync(HttpMethod.Delete, path, null, ct);
    }

    // ---- Focus ----

    public Task<FocusResponse> FocusAsync(FocusBody body, CancellationToken ct) =>
        RequestJsonAsync(
            HttpMethod.Post, "/v1/focus", BeeperJsonContext.Default.FocusResponse, JsonBody(body, BeeperJsonContext.Default.FocusBody), ct);

    // ---- Assets ----

    public async Task<AssetUploadResponse> UploadAssetAsync(string filePath, CancellationToken ct)
    {
        Func<HttpContent?> factory = () =>
        {
            var content = new MultipartFormDataContent();
            var bytes = File.ReadAllBytes(filePath);
            var fileContent = new ByteArrayContent(bytes);
            content.Add(fileContent, "file", Path.GetFileName(filePath));
            return content;
        };

        return await RequestJsonAsync(
            HttpMethod.Post, "/v1/assets/upload", BeeperJsonContext.Default.AssetUploadResponse, factory, ct).ConfigureAwait(false);
    }

    public Task<AssetDownloadResponse> DownloadAssetAsync(string url, CancellationToken ct) =>
        RequestJsonAsync(
            HttpMethod.Post,
            "/v1/assets/download",
            BeeperJsonContext.Default.AssetDownloadResponse,
            JsonBody(new AssetDownloadBody { Url = url }, BeeperJsonContext.Default.AssetDownloadBody),
            ct);

    // ---- Core request plumbing ----

    private static readonly Func<HttpContent?> EmptyJsonBody = () => new StringContent("{}", Encoding.UTF8, "application/json");

    private static Func<HttpContent?> JsonBody<T>(T value, JsonTypeInfo<T> typeInfo) => () =>
    {
        var json = JsonSerializer.Serialize(value, typeInfo);
        return new StringContent(json, Encoding.UTF8, "application/json");
    };

    private async Task<T> RequestJsonAsync<T>(
        HttpMethod method, string pathAndQuery, JsonTypeInfo<T> typeInfo, Func<HttpContent?>? contentFactory, CancellationToken ct)
    {
        using var resp = await SendRawAsync(method, pathAndQuery, contentFactory, allowRetry: true, ct).ConfigureAwait(false);
        await EnsureSuccessAsync(resp, ct).ConfigureAwait(false);

        await using var stream = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        try
        {
            var result = await JsonSerializer.DeserializeAsync(stream, typeInfo, ct).ConfigureAwait(false);
            return result ?? throw new BeeperApiException("Unexpected empty response from Beeper.");
        }
        catch (JsonException)
        {
            throw new BeeperApiException("Could not parse the response from Beeper.");
        }
    }

    private async Task SendNoContentAsync(HttpMethod method, string pathAndQuery, Func<HttpContent?>? contentFactory, CancellationToken ct)
    {
        using var resp = await SendRawAsync(method, pathAndQuery, contentFactory, allowRetry: true, ct).ConfigureAwait(false);
        await EnsureSuccessAsync(resp, ct).ConfigureAwait(false);
    }

    private async Task<HttpResponseMessage> SendRawAsync(
        HttpMethod method, string pathAndQuery, Func<HttpContent?>? contentFactory, bool allowRetry, CancellationToken ct)
    {
        var baseUrl = BaseUrl;
        var token = await _oauth.GetAccessTokenAsync(baseUrl, ct).ConfigureAwait(false);

        using var request = new HttpRequestMessage(method, baseUrl + pathAndQuery);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = contentFactory?.Invoke();

        HttpResponseMessage response;
        try
        {
            response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        }
        catch (HttpRequestException ex)
        {
            throw NotConnected(ex);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            throw NotConnected(ex);
        }

        if (response.StatusCode == HttpStatusCode.Unauthorized && allowRetry)
        {
            response.Dispose();
            await _oauth.RefreshAsync(baseUrl, ct).ConfigureAwait(false);
            return await SendRawAsync(method, pathAndQuery, contentFactory, allowRetry: false, ct).ConfigureAwait(false);
        }

        return response;
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            throw new BeeperApiException("Authentication failed. Please sign in to Beeper again.", unauthorized: true, statusCode: 401);
        }

        string? message = null;
        try
        {
            var raw = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            if (!string.IsNullOrWhiteSpace(raw))
            {
                try
                {
                    var error = JsonSerializer.Deserialize(raw, BeeperJsonContext.Default.BeeperApiError);
                    message = string.IsNullOrWhiteSpace(error?.Message) ? error?.Error : error?.Message;
                }
                catch (JsonException)
                {
                    message = raw.Length > 200 ? raw[..200] : raw;
                }
            }
        }
        catch (Exception)
        {
            // Ignore body read failures and fall back to a generic message.
        }

        throw new BeeperApiException(
            message ?? $"Beeper returned an error ({(int)response.StatusCode}).",
            statusCode: (int)response.StatusCode);
    }

    private static BeeperApiException NotConnected(Exception inner) => new(
        "Cannot reach Beeper Desktop. Make sure Beeper is running and the Desktop API is enabled in Settings → Developers.",
        notConnected: true);
}

// Builds an optional URL query string, skipping null/empty values. Supports
// repeated keys for array parameters.
internal sealed class QueryBuilder
{
    private readonly StringBuilder _sb = new();

    public QueryBuilder Add(string key, string? value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            Append(key, value);
        }

        return this;
    }

    public QueryBuilder AddBool(string key, bool? value)
    {
        if (value.HasValue)
        {
            Append(key, value.Value ? "true" : "false");
        }

        return this;
    }

    public QueryBuilder AddInt(string key, int? value)
    {
        if (value.HasValue)
        {
            Append(key, value.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        return this;
    }

    public string Build() => _sb.Length == 0 ? string.Empty : "?" + _sb;

    private void Append(string key, string value)
    {
        if (_sb.Length > 0)
        {
            _sb.Append('&');
        }

        _sb.Append(Uri.EscapeDataString(key)).Append('=').Append(Uri.EscapeDataString(value));
    }
}
