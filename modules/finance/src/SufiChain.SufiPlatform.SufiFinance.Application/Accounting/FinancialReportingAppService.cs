using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiFinance.Permissions;

namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

[Authorize(SufiFinanceAccountingPermissions.View)]
public class FinancialReportingAppService : SufiApplicationService, IFinancialReportingAppService
{
    private readonly IGeneralLedgerRepository _repository;

    public FinancialReportingAppService(IGeneralLedgerRepository repository)
    {
        _repository = repository;
    }

    public Task<FinancialStatementDto> GetBalanceSheetAsync(GetGeneralLedgerInput input) =>
        BuildAsync(input, "BalanceSheet", AccountType.Asset, AccountType.Liability, AccountType.Equity);

    public Task<FinancialStatementDto> GetProfitAndLossAsync(GetGeneralLedgerInput input) =>
        BuildAsync(input, "ProfitAndLoss", AccountType.Revenue, AccountType.Expense);

    public Task<FinancialStatementDto> GetCashFlowAsync(GetGeneralLedgerInput input) =>
        BuildAsync(input, "CashFlow", AccountType.Asset);

    public async Task<FinancialStatementDto> GetFxGainLossAsync(GetGeneralLedgerInput input)
    {
        var statement = await BuildAsync(
            input,
            "FxGainLoss",
            AccountType.Asset,
            AccountType.Liability,
            AccountType.Equity,
            AccountType.Revenue,
            AccountType.Expense);
        statement.Lines = statement.Lines
            .Where(line => !string.Equals(line.CurrencyCode, line.BaseCurrencyCode, StringComparison.OrdinalIgnoreCase))
            .ToList();
        statement.Totals = new GeneralLedgerTotalsDto
        {
            DebitAmount = statement.Lines.Sum(item => item.DebitAmount),
            CreditAmount = statement.Lines.Sum(item => item.CreditAmount),
            Balance = statement.Lines.Sum(item => item.Balance),
            BaseDebitAmount = statement.Lines.Sum(item => item.BaseDebitAmount),
            BaseCreditAmount = statement.Lines.Sum(item => item.BaseCreditAmount),
            BaseBalance = statement.Lines.Sum(item => item.BaseBalance)
        };
        return statement;
    }

    private async Task<FinancialStatementDto> BuildAsync(
        GetGeneralLedgerInput input,
        string statementType,
        params AccountType[] accountTypes)
    {
        var query = new GeneralLedgerQuery(
            input.ChartOfAccountsId,
            input.FiscalPeriodId,
            input.AccountId,
            input.FromDate,
            input.ToDate,
            input.CurrencyCode,
            input.BaseCurrencyCode,
            input.DimensionId,
            input.DimensionValueId);

        var balances = await _repository.GetAccountBalancesAsync(
            query,
            0,
            int.MaxValue,
            input.Sorting);
        var lines = balances
            .Where(item => accountTypes.Contains(item.AccountType))
            .Select(item => new FinancialStatementLineDto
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
            })
            .ToList();

        var totals = new GeneralLedgerTotalsDto
        {
            DebitAmount = lines.Sum(item => item.DebitAmount),
            CreditAmount = lines.Sum(item => item.CreditAmount),
            Balance = lines.Sum(item => item.Balance),
            BaseDebitAmount = lines.Sum(item => item.BaseDebitAmount),
            BaseCreditAmount = lines.Sum(item => item.BaseCreditAmount),
            BaseBalance = lines.Sum(item => item.BaseBalance)
        };

        return new FinancialStatementDto
        {
            StatementType = statementType,
            FromDate = input.FromDate,
            ToDate = input.ToDate,
            Lines = lines,
            Totals = totals
        };
    }
}
