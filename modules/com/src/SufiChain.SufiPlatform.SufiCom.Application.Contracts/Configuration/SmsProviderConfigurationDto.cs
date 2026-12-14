using Volo.Abp.Data;
using Volo.Abp.ObjectExtending;

namespace SufiChain.SufiPlatform.SufiCom.Configuration;

public class SmsProviderConfigurationDto : IHasExtraProperties
{
    public string ProviderCode { get; set; } = string.Empty;

    public bool IsEnabled { get; set; }

    /// <summary>
    /// False when <see cref="ProviderCode"/> is saved but no matching SMS channel is registered
    /// (for example a commercial OTP module that is not composed into this host).
    /// </summary>
    public bool IsProviderInstalled { get; set; } = true;

    public bool HasStoredSensitiveSettings { get; set; }

    public ExtraPropertyDictionary ExtraProperties { get; set; }

    public SmsProviderConfigurationDto()
    {
        ExtraProperties = new ExtraPropertyDictionary();
    }
}
