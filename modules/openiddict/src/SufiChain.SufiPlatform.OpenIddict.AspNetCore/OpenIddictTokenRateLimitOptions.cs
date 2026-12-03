namespace SufiChain.SufiPlatform.OpenIddict;

public sealed class OpenIddictTokenRateLimitOptions
{
    public const string SectionName = "OpenIddict:TokenRateLimit";

    /// <summary>When false, POST /connect/token is not limited.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Requests allowed per client IP and client_id in each window.</summary>
    public int PermitLimit { get; set; } = 30;

    public int WindowSeconds { get; set; } = 60;

    public int QueueLimit { get; set; }
}
