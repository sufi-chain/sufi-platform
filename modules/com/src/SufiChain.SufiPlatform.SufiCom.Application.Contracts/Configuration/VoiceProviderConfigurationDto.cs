using Volo.Abp.Data;
using Volo.Abp.ObjectExtending;

namespace SufiChain.SufiPlatform.SufiCom.Configuration;

public class VoiceProviderConfigurationDto : IHasExtraProperties
{
    public string ProviderCode { get; set; } = string.Empty;

    public bool IsEnabled { get; set; }

    public bool HasStoredSensitiveSettings { get; set; }

    public ExtraPropertyDictionary ExtraProperties { get; set; }

    public VoiceProviderConfigurationDto()
    {
        ExtraProperties = new ExtraPropertyDictionary();
    }
}
