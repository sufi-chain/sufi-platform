using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiFinance.Permissions;

namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

[Authorize(SufiFinanceAccountingPermissions.View)]
public class GeneralLedgerAppService : SufiApplicationService, IGeneralLedgerAppService
{
    private readonly IGeneralLedgerRepository _repository;

    public GeneralLedgerAppService(IGeneralLedgerRepository repository)
    {
        _repository = repository;
    }

    public async Task<PagedResultDto<GeneralLedgerAccountBalanceDto>> GetAccountBalancesAsync(
        GetGeneralLedgerInput input)
    {
        var query = ToQuery(input);
        var items = await _repository.GetAccountBalancesAsync(
            query, input.SkipCount, input.MaxResultCount, input.Sorting);

        return new PagedResultDto<GeneralLedgerAccountBalanceDto>(
            await _repository.GetAccountBalanceCountAsync(query),
            items.Select(Map).ToList());
    }

    public async Task<GeneralLedgerTrialBalanceDto> GetTrialBalanceAsync(
        GetGeneralLedgerInput input)
    {
        var query = ToQuery(input);
        var accounts = await _repository.GetAccountBalancesAsync(
            query, 0, int.MaxValue, input.Sorting);

        return new GeneralLedgerTrialBalanceDto
        {
            Accounts = accounts.Select(Map).ToList(),
            Totals = Map(await _repository.GetTotalsAsync(query))
        };
    }

    public async Task<PagedResultDto<GeneralLedgerLineDto>> GetLinesAsync(
        GetGeneralLedgerInput input)
    {
        var query = ToQuery(input);
        var items = await _repository.GetLinesAsync(
            query, input.SkipCount, input.MaxResultCount, input.Sorting);

        return new PagedResultDto<GeneralLedgerLineDto>(
            await _repository.GetLineCountAsync(query),
            items.Select(Map).ToList());
    }

    private static GeneralLedgerQuery ToQuery(GetGeneralLedgerInput input) =>
        new(
            input.ChartOfAccountsId,
            input.FiscalPeriodId,
            input.AccountId,
            input.FromDate,
            input.ToDate,
            input.CurrencyCode,
            input.BaseCurrencyCode,
            input.DimensionId,
            input.DimensionValueId);

    private static GeneralLedgerAccountBalanceDto Map(GeneralLedgerAccountBalance item) => new()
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
    };

    private static GeneralLedgerLineDto Map(GeneralLedgerLine item) => new()
    {
        Id = item.JournalLineId,
        JournalEntryId = item.JournalEntryId,
        AccountId = item.AccountId,
        ChartOfAccountsId = item.ChartOfAccountsId,
        JournalId = item.JournalId,
        FiscalPeriodId = item.FiscalPeriodId,
        EntryNumber = item.EntryNumber,
        EntryDate = item.EntryDate,
        PostedAt = item.PostedAt,
        CurrencyCode = item.CurrencyCode,
        BaseCurrencyCode = item.BaseCurrencyCode,
        DebitAmount = item.DebitAmount,
        CreditAmount = item.CreditAmount,
        BaseDebitAmount = item.BaseDebitAmount,
        BaseCreditAmount = item.BaseCreditAmount,
        SourceType = item.SourceType,
        SourceId = item.SourceId,
        SourceEventId = item.SourceEventId,
        Description = item.Description
    };

    private static GeneralLedgerTotalsDto Map(GeneralLedgerTotals item) => new()
    {
        DebitAmount = item.DebitAmount,
        CreditAmount = item.CreditAmount,
        Balance = item.Balance,
        BaseDebitAmount = item.BaseDebitAmount,
        BaseCreditAmount = item.BaseCreditAmount,
        BaseBalance = item.BaseBalance
    };
}
