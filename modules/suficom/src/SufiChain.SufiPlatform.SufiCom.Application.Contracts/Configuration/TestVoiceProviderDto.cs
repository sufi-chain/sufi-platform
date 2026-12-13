using System.ComponentModel.DataAnnotations;
using Volo.Abp.Data;
using Volo.Abp.ObjectExtending;

namespace SufiChain.SufiPlatform.SufiCom.Configuration;

public class TestVoiceProviderDto : IHasExtraProperties
{
    [Required]
    [StringLength(100)]
    public string ProviderCode { get; set; } = string.Empty;

    [Required]
    [Phone]
    public string TestPhoneNumber { get; set; } = string.Empty;

    public string TestMessage { get; set; } = "This is a test voice call from SufiCom.";

    public ExtraPropertyDictionary ExtraProperties { get; set; }

    public TestVoiceProviderDto()
    {
        ExtraProperties = new ExtraPropertyDictionary();
    }
}
