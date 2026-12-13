using System.Collections.Generic;
using SufiChain.SufiPlatform.SufiCom.Channels;

namespace SufiChain.SufiPlatform.SufiCom.Configuration;

public class VoiceProviderInfoDto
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
