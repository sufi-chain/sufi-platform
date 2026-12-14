using System.ComponentModel.DataAnnotations;
using Volo.Abp.Data;
using Volo.Abp.ObjectExtending;

namespace SufiChain.SufiPlatform.SufiCom.Configuration;

public class UpdateVoiceProviderConfigurationDto : IHasExtraProperties
{
    [StringLength(100)]
    public string ProviderCode { get; set; } = string.Empty;

    public bool IsEnabled { get; set; }

    public ExtraPropertyDictionary ExtraProperties { get; set; }

    public UpdateVoiceProviderConfigurationDto()
    {
        ExtraProperties = new ExtraPropertyDictionary();
    }
}
