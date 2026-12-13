using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiFinance.Accounting;
using SufiChain.SufiPlatform.SufiFinance.Blazor;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.SufiFinance.Pages.Accounting;

public partial class AccountingOverview : SufiFinanceComponentBase
{
    protected static class LoadingKeys
    {
        public const string Load = "load";
    }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;

    private IFinancialReportingAppService Reporting =>
        LazyGetRequiredService(ref _reporting);

    private IFinancialReportingAppService? _reporting;
    private FinancialStatementDto? _statement;
    private string? _errorMessage;
    private string? _statementType;
    private DateOnly? _fromDate;
    private DateOnly? _toDate;
    private string? _currencyCode;

    private IGeneralLedgerAppService Ledger => LazyGetRequiredService(ref _ledger);
    private IGeneralLedgerAppService? _ledger;

    private string StatementTitle => _statement?.StatementType switch
    {
        "ProfitAndLoss" => L["Accounting:ProfitAndLoss"],
        "CashFlow" => L["Accounting:CashFlow"],
        "FxGainLoss" => L["Accounting:FxGainLoss"],
        "TrialBalance" => L["Accounting:TrialBalance"],
        _ => L["Accounting:BalanceSheet"]
    };

    protected override Task OnInitializedAsync()
    {
        PageLayout.Title = L["Menu:SufiFinance.Accounting"];
        return Task.CompletedTask;
    }

    protected Task OnCurrencyChangedAsync(string? value)
    {
        _currencyCode = string.IsNullOrWhiteSpace(value) ? null : value;
        return Task.CompletedTask;
    }

    protected Task LoadBalanceSheetAsync() => LoadAsync("BalanceSheet");

    protected Task LoadProfitAndLossAsync() => LoadAsync("ProfitAndLoss");

    protected Task LoadCashFlowAsync() => LoadAsync("CashFlow");

    protected Task LoadFxGainLossAsync() => LoadAsync("FxGainLoss");

    protected Task LoadTrialBalanceAsync() => LoadAsync("TrialBalance");

    protected Task RefreshAsync() =>
        _statementType is null ? Task.CompletedTask : LoadAsync(_statementType);

    private Task LoadAsync(string statementType) =>
        ExecuteWithLoadingAsync(async () =>
        {
            _errorMessage = null;
            _statementType = statementType;
            var input = BuildInput();
            _statement = statementType switch
            {
                "ProfitAndLoss" => await Reporting.GetProfitAndLossAsync(input),
                "CashFlow" => await Reporting.GetCashFlowAsync(input),
                "FxGainLoss" => await Reporting.GetFxGainLossAsync(input),
                "TrialBalance" => MapTrialBalance(await Ledger.GetTrialBalanceAsync(input)),
                _ => await Reporting.GetBalanceSheetAsync(input)
            };
        }, LoadingKeys.Load);

    private static FinancialStatementDto MapTrialBalance(GeneralLedgerTrialBalanceDto trial) => new()
    {
        StatementType = "TrialBalance",
        Lines = trial.Accounts.Select(item => new FinancialStatementLineDto
        {
            AccountId = item.AccountId,
            ChartOfAccountsId = item.ChartOfAccountsId,
            AccountCode = item.AccountCode,
            AccountName = item.AccountName,
            AccountType = item.AccountType,
            CurrencyCode = item.CurrencyCode,
            BaseCurrencyCode = item.BaseCurrencyCode,
            DebitAmount = item.DebitAmount,
            CreditAmount = item.CreditAmount,
            Balance = item.Balance,
            BaseDebitAmount = item.BaseDebitAmount,
            BaseCreditAmount = item.BaseCreditAmount,
            BaseBalance = item.BaseBalance
        }).ToList(),
        Totals = trial.Totals
    };

    private GetGeneralLedgerInput BuildInput() => new()
    {
        FromDate = _fromDate?.ToDateTime(TimeOnly.MinValue),
        ToDate = _toDate?.ToDateTime(TimeOnly.MaxValue),
        CurrencyCode = string.IsNullOrWhiteSpace(_currencyCode) ? null : _currencyCode.Trim().ToUpperInvariant()
    };

    protected override Task HandleErrorAsync(Exception exception)
    {
        Logger.LogWarning(exception, "Accounting statement could not be loaded.");
        _errorMessage = L["Accounting:LoadFailed"];
        return Task.CompletedTask;
    }
}
