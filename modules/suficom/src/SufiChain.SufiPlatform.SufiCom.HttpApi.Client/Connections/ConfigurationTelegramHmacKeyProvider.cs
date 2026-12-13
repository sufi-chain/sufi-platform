using Microsoft.Extensions.Configuration;
using SufiChain.SufiPlatform.SufiCom.Connections;

namespace SufiChain.SufiPlatform.SufiCom.Connections;

/// <summary>
/// Iran-side HMAC key. Empty skips signing, which is the direct-mode and local-development case.
/// </summary>
public class ConfigurationTelegramHmacKeyProvider : ITelegramHmacKeyProvider
{
    private readonly IConfiguration _configuration;

    public ConfigurationTelegramHmacKeyProvider(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public string? GetSharedKey() => _configuration["ForeignHost:Hmac:SharedKey"];
}
