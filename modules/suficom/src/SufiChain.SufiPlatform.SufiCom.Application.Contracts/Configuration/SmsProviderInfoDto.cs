using SufiChain.SufiPlatform.SufiCom.Channels;
using System.Collections.Generic;

namespace SufiChain.SufiPlatform.SufiCom.Configuration;

/// <summary>
/// Information about an available SMS provider
/// </summary>
public class SmsProviderInfoDto
{
    public string ProviderCode { get; set; } = string.Empty;
    public string ProviderName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string LogoUrl { get; set; } = string.Empty;
    public string WebsiteUrl { get; set; } = string.Empty;
    public int Priority { get; set; }
    public List<string> Capabilities { get; set; } = new();
    public List<ProviderSettingField> RequiredSettings { get; set; } = new();
    public bool IsInstalled { get; set; }
}

