using System.Collections.Generic;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiCom.Configuration;

public interface ISmsProviderConfigurationAppService : IApplicationService
{
    /// <summary>
    /// Get current tenant's SMS provider configuration
    /// </summary>
    Task<SmsProviderConfigurationDto?> GetConfigurationAsync();
    
    /// <summary>
    /// Update or create SMS provider configuration for current tenant
    /// </summary>
    Task<SmsProviderConfigurationDto> UpdateConfigurationAsync(UpdateSmsProviderConfigurationDto input);
    
    /// <summary>
    /// Get list of all available (installed) SMS providers
    /// </summary>
    Task<List<SmsProviderInfoDto>> GetAvailableProvidersAsync();
    
    /// <summary>
    /// Test SMS provider with given settings
    /// Sends a test SMS to verify configuration
    /// </summary>
    Task<TestSmsResultDto> TestProviderAsync(TestSmsProviderDto input);
    
    /// <summary>
    /// Disable SMS sending for current tenant
    /// </summary>
    Task DisableProviderAsync();
}

