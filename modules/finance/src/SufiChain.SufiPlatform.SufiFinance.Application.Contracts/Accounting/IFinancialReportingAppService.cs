using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

public interface IFinancialReportingAppService : IApplicationService
{
    Task<FinancialStatementDto> GetBalanceSheetAsync(GetGeneralLedgerInput input);
    Task<FinancialStatementDto> GetProfitAndLossAsync(GetGeneralLedgerInput input);
    Task<FinancialStatementDto> GetCashFlowAsync(GetGeneralLedgerInput input);
    Task<FinancialStatementDto> GetFxGainLossAsync(GetGeneralLedgerInput input);
}
