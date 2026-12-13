using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.SufiFinance.Accounting;

namespace SufiChain.SufiPlatform.SufiFinance.Controllers;

[Route("api/finance/accounting")]
public class AccountingController : SufiControllerBase, IGeneralLedgerAppService
{
    private readonly IGeneralLedgerAppService _generalLedger;

    public AccountingController(IGeneralLedgerAppService generalLedger)
    {
        _generalLedger = generalLedger;
    }

    [HttpGet("balances")]
    public virtual Task<PagedResultDto<GeneralLedgerAccountBalanceDto>> GetAccountBalancesAsync(
        GetGeneralLedgerInput input) =>
        _generalLedger.GetAccountBalancesAsync(input);

    [HttpGet("trial-balance")]
    public virtual Task<GeneralLedgerTrialBalanceDto> GetTrialBalanceAsync(
        GetGeneralLedgerInput input) =>
        _generalLedger.GetTrialBalanceAsync(input);

    [HttpGet("lines")]
    public virtual Task<PagedResultDto<GeneralLedgerLineDto>> GetLinesAsync(
        GetGeneralLedgerInput input) =>
        _generalLedger.GetLinesAsync(input);
}

[Route("api/finance/accounting/reports")]
public class FinancialReportingController : SufiControllerBase, IFinancialReportingAppService
{
    private readonly IFinancialReportingAppService _reporting;

    public FinancialReportingController(IFinancialReportingAppService reporting)
    {
        _reporting = reporting;
    }

    [HttpGet("balance-sheet")]
    public virtual Task<FinancialStatementDto> GetBalanceSheetAsync(
        GetGeneralLedgerInput input) =>
        _reporting.GetBalanceSheetAsync(input);

    [HttpGet("profit-and-loss")]
    public virtual Task<FinancialStatementDto> GetProfitAndLossAsync(
        GetGeneralLedgerInput input) =>
        _reporting.GetProfitAndLossAsync(input);

    [HttpGet("cash-flow")]
    public virtual Task<FinancialStatementDto> GetCashFlowAsync(
        GetGeneralLedgerInput input) =>
        _reporting.GetCashFlowAsync(input);

    [HttpGet("fx-gain-loss")]
    public virtual Task<FinancialStatementDto> GetFxGainLossAsync(
        GetGeneralLedgerInput input) =>
        _reporting.GetFxGainLossAsync(input);
}
