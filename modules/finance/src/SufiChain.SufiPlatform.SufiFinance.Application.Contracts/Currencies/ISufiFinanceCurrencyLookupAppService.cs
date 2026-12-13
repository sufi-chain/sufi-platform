using SufiChain.SufiPlatform.Application.Dtos;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiFinance.Currencies;

/// <summary>
/// sufi-chain#483: active currencies for pickers (SufiFinanceCurrencySelect). Readable with Currencies.Default or any
/// permission another module adds to <see cref="SufiFinanceCurrencyLookupOptions.ReadPermissions"/>.
/// Never anonymous.
/// </summary>
public interface ISufiFinanceCurrencyLookupAppService : IApplicationService
{
    Task<ListResultDto<CurrencyDto>> GetActiveListAsync();
}
