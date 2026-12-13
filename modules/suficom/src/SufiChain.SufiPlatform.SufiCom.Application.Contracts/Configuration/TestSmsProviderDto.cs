using System.ComponentModel.DataAnnotations;
using Volo.Abp.Data;
using Volo.Abp.ObjectExtending;

namespace SufiChain.SufiPlatform.SufiCom.Configuration;

public class TestSmsProviderDto : IHasExtraProperties
{
    [Required]
    [StringLength(100)]
    public string ProviderCode { get; set; } = string.Empty;
    
    [Required]
    [Phone]
    public string TestPhoneNumber { get; set; } = string.Empty;
    
    public string TestMessage { get; set; } = "This is a test message from SufiCom.";
    
    /// <summary>
    /// False (default) sends a plain message. True exercises the provider's OTP route with a generated code.
    /// Providers without a dedicated OTP route send the code as a plain message, as login does.
    /// </summary>
    public bool UseOtpRoute { get; set; }

    /// <summary>
    /// Provider settings to test with
    /// </summary>
    public ExtraPropertyDictionary ExtraProperties { get; set; }
    
    public TestSmsProviderDto()
    {
        ExtraProperties = new ExtraPropertyDictionary();
    }
}

