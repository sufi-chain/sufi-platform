namespace SufiChain.SufiPlatform.CLI.Auth;

public sealed class CliCredential
{
    public string AccessToken { get; set; } = string.Empty;

    public string? RefreshToken { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }

    public string Authority { get; set; } = string.Empty;
}
