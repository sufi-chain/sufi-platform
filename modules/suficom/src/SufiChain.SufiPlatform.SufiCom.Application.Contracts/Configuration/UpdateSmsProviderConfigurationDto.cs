using System.ComponentModel.DataAnnotations;
using Volo.Abp.Data;
using Volo.Abp.ObjectExtending;

namespace SufiChain.SufiPlatform.SufiCom.Configuration;

public class UpdateSmsProviderConfigurationDto : IHasExtraProperties
{
    [Required]
    [StringLength(100)]
    public string ProviderCode { get; set; } = string.Empty;
    
    public bool IsEnabled { get; set; }
    
    /// <summary>
    /// Provider-specific settings (ApiKey, SenderNumber, TimeoutSeconds, etc.)
    /// Stored as extra properties for flexibility
    /// </summary>
    public ExtraPropertyDictionary ExtraProperties { get; set; }
    
    public UpdateSmsProviderConfigurationDto()
    {
        ExtraProperties = new ExtraPropertyDictionary();
    }
}

