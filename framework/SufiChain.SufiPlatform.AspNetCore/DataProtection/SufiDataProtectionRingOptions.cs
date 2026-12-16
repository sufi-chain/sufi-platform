namespace SufiChain.SufiPlatform.AspNetCore.DataProtection;

public sealed class SufiDataProtectionRingOptions
{
    public string? ApplicationName { get; set; }

    public string? EnvironmentName { get; set; }

    public string? RedisKey { get; set; }

    public string? CertificateThumbprint { get; set; }
}
