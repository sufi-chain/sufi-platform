using System.Text.Json;
using System.Text.Json.Serialization;

namespace SufiChain.SufiPlatform.CLI.Auth;

public static class AuthorizationCodeLogin
{
    public const string ClientId = "SufiPlatform_CLI";

    public const string RedirectUri = "http://127.0.0.1:8765/signin-oidc";

    public const string DefaultAuthority = "https://console.sufichain.com";

    public static string BuildAuthorizeUrl(string authority, string challenge, string state, string? redirectUri = null)
    {
        var query = new Dictionary<string, string>
        {
            ["client_id"] = ClientId,
            ["response_type"] = "code",
            ["scope"] = "openid profile email roles SufiPlatform offline_access",
            ["redirect_uri"] = redirectUri ?? RedirectUri,
            ["code_challenge"] = challenge,
            ["code_challenge_method"] = "S256",
            ["state"] = state
        };
        return Authority(authority) + "/connect/authorize?" + string.Join("&",
            query.Select(pair => Uri.EscapeDataString(pair.Key) + "=" + Uri.EscapeDataString(pair.Value)));
    }

    public static async Task<CliCredential> ExchangeAsync(
        HttpClient http,
        string authority,
        string code,
        string verifier,
        string? redirectUri = null,
        CancellationToken cancellationToken = default)
    {
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["client_id"] = ClientId,
            ["code"] = code,
            ["redirect_uri"] = redirectUri ?? RedirectUri,
            ["code_verifier"] = verifier
        });
        using var response = await http.PostAsync(
            Authority(authority) + "/connect/token",
            content,
            cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var payload = await JsonSerializer.DeserializeAsync<TokenPayload>(stream, cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("The console returned an empty token response.");
        if (string.IsNullOrWhiteSpace(payload.AccessToken))
        {
            throw new InvalidOperationException("The console did not return an access token.");
        }

        var lifetime = payload.ExpiresIn > 0 ? payload.ExpiresIn : 3600;
        return new CliCredential
        {
            AccessToken = payload.AccessToken,
            RefreshToken = payload.RefreshToken,
            ExpiresAt = DateTimeOffset.UtcNow.AddSeconds(lifetime),
            Authority = Authority(authority)
        };
    }

    private static string Authority(string authority)
    {
        if (string.IsNullOrWhiteSpace(authority))
        {
            return DefaultAuthority;
        }

        return authority.Trim().TrimEnd('/');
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
