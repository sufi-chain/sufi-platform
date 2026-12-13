using SufiChain.SufiPlatform.Application.Dtos;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public interface IAdminGatewayConfigAppService : IApplicationService
{
    Task<List<ProviderDescriptorDto>> GetProvidersAsync();
    Task<PaymentCallbackOriginDto> GetCallbackOriginAsync(string? providerKey = null);
    Task<PagedResultDto<GatewayConfigDto>> GetListAsync(GetGatewayConfigsInput input);
    Task<GatewayConfigDto> GetAsync(Guid id);
    Task<GatewayConfigDto> CreateAsync(SaveGatewayConfigDto input);
    Task<GatewayConfigDto> UpdateAsync(Guid id, SaveGatewayConfigDto input);
    Task<GatewayConfigDto> TestAsync(Guid id);
    Task SetActiveAsync(Guid id, bool isActive);
}
