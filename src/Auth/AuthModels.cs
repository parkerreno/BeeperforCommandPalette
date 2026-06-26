// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Text.Json.Serialization;

namespace BeeperForCommandPalette.Auth;

// RFC 8414 authorization server metadata (subset we use).
public sealed class OAuthServerMetadata
{
    [JsonPropertyName("authorization_endpoint")]
    public string? AuthorizationEndpoint { get; set; }

    [JsonPropertyName("token_endpoint")]
    public string? TokenEndpoint { get; set; }

    [JsonPropertyName("registration_endpoint")]
    public string? RegistrationEndpoint { get; set; }
}

// RFC 6749 token endpoint response.
public sealed class TokenResponse
{
    [JsonPropertyName("access_token")]
    public string? AccessToken { get; set; }

    [JsonPropertyName("refresh_token")]
    public string? RefreshToken { get; set; }

    [JsonPropertyName("token_type")]
    public string? TokenType { get; set; }

    [JsonPropertyName("expires_in")]
    public long? ExpiresIn { get; set; }

    [JsonPropertyName("scope")]
    public string? Scope { get; set; }

    [JsonPropertyName("error")]
    public string? Error { get; set; }

    [JsonPropertyName("error_description")]
    public string? ErrorDescription { get; set; }
}

// RFC 7591 dynamic client registration request (public client + PKCE).
public sealed class ClientRegistrationRequest
{
    [JsonPropertyName("client_name")]
    public string? ClientName { get; set; }

    [JsonPropertyName("redirect_uris")]
    public System.Collections.Generic.List<string> RedirectUris { get; set; } = new();

    [JsonPropertyName("grant_types")]
    public System.Collections.Generic.List<string> GrantTypes { get; set; } = new();

    [JsonPropertyName("response_types")]
    public System.Collections.Generic.List<string> ResponseTypes { get; set; } = new();

    [JsonPropertyName("token_endpoint_auth_method")]
    public string? TokenEndpointAuthMethod { get; set; }

    [JsonPropertyName("scope")]
    public string? Scope { get; set; }
}

// RFC 7591 dynamic client registration response (subset we use).
public sealed class ClientRegistrationResponse
{
    [JsonPropertyName("client_id")]
    public string? ClientId { get; set; }

    [JsonPropertyName("client_secret")]
    public string? ClientSecret { get; set; }
}

// Persisted token material (DPAPI-encrypted at rest).
public sealed class TokenSet
{
    [JsonPropertyName("accessToken")]
    public string? AccessToken { get; set; }

    [JsonPropertyName("refreshToken")]
    public string? RefreshToken { get; set; }

    // Unix seconds when the access token expires (0 = unknown).
    [JsonPropertyName("expiresAtUnix")]
    public long ExpiresAtUnix { get; set; }

    // Base URL the token was issued for, so a changed base URL invalidates it.
    [JsonPropertyName("baseUrl")]
    public string? BaseUrl { get; set; }

    // The OAuth client id used to obtain the token (dynamically registered or the
    // fixed fallback), needed to refresh.
    [JsonPropertyName("clientId")]
    public string? ClientId { get; set; }
}
