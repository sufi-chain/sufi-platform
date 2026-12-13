using System.Collections.Generic;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiCom.Configuration;

public interface IVoiceProviderConfigurationAppService : IApplicationService
{
    Task<VoiceProviderConfigurationDto?> GetConfigurationAsync();

    Task<VoiceProviderConfigurationDto> UpdateConfigurationAsync(UpdateVoiceProviderConfigurationDto input);

    Task<List<VoiceProviderInfoDto>> GetAvailableProvidersAsync();

    Task<TestVoiceResultDto> TestProviderAsync(TestVoiceProviderDto input);

    Task DisableProviderAsync();
}
