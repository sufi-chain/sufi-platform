using SufiChain.SufiPlatform.Application.Dtos;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

public interface IGeneralLedgerAppService : IApplicationService
{
    Task<PagedResultDto<GeneralLedgerAccountBalanceDto>> GetAccountBalancesAsync(
        GetGeneralLedgerInput input);

    Task<GeneralLedgerTrialBalanceDto> GetTrialBalanceAsync(
        GetGeneralLedgerInput input);

    Task<PagedResultDto<GeneralLedgerLineDto>> GetLinesAsync(
        GetGeneralLedgerInput input);
}
