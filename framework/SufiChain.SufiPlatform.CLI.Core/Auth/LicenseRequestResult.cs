namespace SufiChain.SufiPlatform.CLI.Auth;

public sealed class LicenseRequestResult
{
    public string LicenseId { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public string KeyType { get; set; } = "free";

    public string? Token { get; set; }

    public string? PublicKeyPem { get; set; }

    public string? ConfirmUrl { get; set; }
}
