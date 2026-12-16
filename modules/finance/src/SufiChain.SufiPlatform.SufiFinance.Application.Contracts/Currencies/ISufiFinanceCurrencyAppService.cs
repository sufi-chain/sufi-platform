using SufiChain.SufiPlatform.Application.Dtos;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiFinance.Currencies;

public interface ISufiFinanceCurrencyAppService : IApplicationService
{
    Task<CurrencyDto> GetAsync(Guid id);
    Task<PagedResultDto<CurrencyDto>> GetListAsync(GetCurrencyListInput input);
    Task<CurrencyDto> CreateAsync(CreateUpdateCurrencyDto input);
    Task<CurrencyDto> UpdateAsync(Guid id, CreateUpdateCurrencyDto input);
    Task SetActiveAsync(Guid id, bool isActive);
    Task DeleteAsync(Guid id);
}
