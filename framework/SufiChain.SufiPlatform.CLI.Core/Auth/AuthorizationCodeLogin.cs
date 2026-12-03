using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SufiChain.SufiPlatform.CLI.Auth;

public static class AuthorizationCodeLogin
{
    public const string ClientId = "SufiPlatform_CLI";

    public const string RedirectUri = "http://127.0.0.1:8765/signin-oidc";

    public const string DefaultAuthority = "https://console.sufichain.com";

    public const string RequestedScopes = "openid profile email roles SufiPlatform offline_access";

    public const string TokenPath = "/connect/token";

    public const string RevocationPath = "/connect/revocation";

    public static readonly TimeSpan DefaultLoopbackTimeout = TimeSpan.FromMinutes(5);

    public static string CreateState() =>
        Pkce.Base64Url(RandomNumberGenerator.GetBytes(32));

    public static string RequireSecureAuthority(string? authority)
    {
        var normalized = string.IsNullOrWhiteSpace(authority)
            ? DefaultAuthority
            : authority.Trim().TrimEnd('/');
        if (!Uri.TryCreate(normalized, UriKind.Absolute, out var uri) || string.IsNullOrEmpty(uri.Host))
        {
            throw new InvalidOperationException("The authority must be an absolute URL.");
        }

        if (string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            return normalized;
        }

        if (string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) && uri.IsLoopback)
        {
            return normalized;
        }

        throw new InvalidOperationException(
            "An http authority is only allowed for localhost. Use https for any other host.");
    }

    public static string BuildAuthorizeUrl(string authority, string challenge, string state, string? redirectUri = null)
    {
        var query = new Dictionary<string, string>
        {
            ["client_id"] = ClientId,
            ["response_type"] = "code",
            ["scope"] = RequestedScopes,
            ["redirect_uri"] = redirectUri ?? RedirectUri,
            ["code_challenge"] = challenge,
            ["code_challenge_method"] = "S256",
            ["state"] = state
        };
        return RequireSecureAuthority(authority) + "/connect/authorize?" + string.Join("&",
            query.Select(pair => Uri.EscapeDataString(pair.Key) + "=" + Uri.EscapeDataString(pair.Value)));
    }

    public static Task<CliCredential> ExchangeAsync(
        HttpClient http,
        string authority,
        string code,
        string verifier,
        string? redirectUri = null,
        CancellationToken cancellationToken = default)
    {
        return RequestTokenAsync(
            http,
            authority,
            new Dictionary<string, string>
            {
                ["grant_type"] = "authorization_code",
                ["client_id"] = ClientId,
                ["code"] = code,
                ["redirect_uri"] = redirectUri ?? RedirectUri,
                ["code_verifier"] = verifier
            },
            cancellationToken);
    }

    public static Task<CliCredential> RefreshAsync(
        HttpClient http,
        CliCredential current,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(current.RefreshToken))
        {
            throw new CliLoginRequiredException();
        }

        return RequestTokenAsync(
            http,
            current.Authority,
            new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["client_id"] = ClientId,
                ["refresh_token"] = current.RefreshToken
            },
            cancellationToken,
            current.RefreshToken);
    }

    public static async Task RevokeAsync(
        HttpClient http,
        CliCredential credential,
        CancellationToken cancellationToken = default)
    {
        var authority = RequireSecureAuthority(credential.Authority);
        if (!string.IsNullOrWhiteSpace(credential.RefreshToken))
        {
            await RevokeOneAsync(http, authority, credential.RefreshToken, "refresh_token", cancellationToken);
        }

        if (!string.IsNullOrWhiteSpace(credential.AccessToken))
        {
            await RevokeOneAsync(http, authority, credential.AccessToken, "access_token", cancellationToken);
        }
    }

    public static async Task LogoutAsync(
        ICliCredentialStore store,
        HttpClient http,
        CancellationToken cancellationToken = default)
    {
        var credential = store.TryRead();
        if (credential != null)
        {
            await RevokeAsync(http, credential, cancellationToken);
        }

        store.Clear();
    }

    private static async Task RevokeOneAsync(
        HttpClient http,
        string authority,
        string token,
        string tokenTypeHint,
        CancellationToken cancellationToken)
    {
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["token"] = token,
            ["token_type_hint"] = tokenTypeHint,
            ["client_id"] = ClientId
        });
        using var response = await http.PostAsync(authority + RevocationPath, content, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    private static async Task<CliCredential> RequestTokenAsync(
        HttpClient http,
        string authority,
        Dictionary<string, string> form,
        CancellationToken cancellationToken,
        string? previousRefreshToken = null)
    {
        var normalized = RequireSecureAuthority(authority);
        using var content = new FormUrlEncodedContent(form);
        using var response = await http.PostAsync(normalized + TokenPath, content, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var payload = await JsonSerializer.DeserializeAsync<TokenPayload>(stream, cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("The console returned an empty token response.");
        if (string.IsNullOrWhiteSpace(payload.AccessToken))
        {
            throw new InvalidOperationException("The console did not return an access token.");
        }

        var lifetime = payload.ExpiresIn > 0 ? payload.ExpiresIn : 3600;
        var refreshToken = string.IsNullOrWhiteSpace(payload.RefreshToken)
            ? previousRefreshToken
            : payload.RefreshToken;
        return new CliCredential
        {
            AccessToken = payload.AccessToken,
            RefreshToken = refreshToken,
            ExpiresAt = DateTimeOffset.UtcNow.AddSeconds(lifetime),
            Authority = normalized
        };
    }

    private sealed class TokenPayload
    {
        [JsonPropertyName("access_token")]
        public string? AccessToken { get; set; }

        [JsonPropertyName("refresh_token")]
        public string? RefreshToken { get; set; }

        [JsonPropertyName("expires_in")]
        public int ExpiresIn { get; set; }
    }
}
