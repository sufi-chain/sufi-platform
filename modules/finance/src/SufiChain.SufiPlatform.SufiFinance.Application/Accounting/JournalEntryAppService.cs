using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiFinance.Permissions;

namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

[Authorize(SufiFinanceAccountingPermissions.View)]
public class JournalEntryAppService : SufiApplicationService, IJournalEntryAppService
{
    private readonly IJournalEntryRepository _entries;
    private readonly IJournalRepository _journals;
    private readonly IFiscalYearRepository _years;
    private readonly IChartOfAccountsRepository _charts;

    public JournalEntryAppService(
        IJournalEntryRepository entries,
        IJournalRepository journals,
        IFiscalYearRepository years,
        IChartOfAccountsRepository charts)
    {
        _entries = entries;
        _journals = journals;
        _years = years;
        _charts = charts;
    }

    [Authorize(SufiFinanceAccountingPermissions.PostEntries)]
    public async Task<JournalEntryDto> CreateDraftAsync(CreateJournalEntryDto input)
    {
        var journal = await _journals.GetAsync(input.JournalId);
        if (!journal.IsActive)
            throw new Volo.Abp.BusinessException(SufiFinanceErrorCodes.AccountingJournalInactive);

        var year = await _years.GetAsync(input.FiscalYearId, includeDetails: true);
        var period = year.GetPeriod(input.FiscalPeriodId);
        EnsureDateInPeriod(input.EntryDate, period);

        var existing = await _entries.FindBySourceAsync(input.SourceType, input.SourceId);
        if (existing is not null)
            throw new Volo.Abp.BusinessException(SufiFinanceErrorCodes.AccountingSourceAlreadyPosted);

        var chart = await _charts.GetAsync(input.ChartOfAccountsId, includeDetails: true);
        var entry = new JournalEntry(
            GuidGenerator.Create(), CurrentTenant.Id, input.JournalId, input.FiscalPeriodId,
            input.EntryNumber, input.EntryDate, input.CurrencyCode, input.BaseCurrencyCode,
            new AccountingSourceReference(input.SourceType, input.SourceId, input.SourceEventId),
            input.Description);

        foreach (var line in input.Lines)
        {
            var account = chart.Accounts.FirstOrDefault(item => item.Id == line.AccountId)
                ?? throw new Volo.Abp.BusinessException(SufiFinanceErrorCodes.AccountingAccountNotFound);
            if (account.Status != AccountStatus.Active)
                throw new Volo.Abp.BusinessException(SufiFinanceErrorCodes.AccountingAccountInactive);
            if (!account.IsPostingAllowed)
                throw new Volo.Abp.BusinessException(SufiFinanceErrorCodes.AccountingAccountNotPostingAllowed);

            entry.AddLine(GuidGenerator.Create(), line.AccountId, line.DebitAmount, line.CreditAmount,
                line.BaseDebitAmount, line.BaseCreditAmount, line.Dimensions, line.Description);
        }

        return Map(await _entries.InsertAsync(entry, autoSave: true));
    }

    [Authorize(SufiFinanceAccountingPermissions.PostEntries)]
    public async Task<JournalEntryDto> PostAsync(Guid id)
    {
        var entry = await _entries.GetAsync(id, includeDetails: true);
        if (entry.FiscalPeriodId == Guid.Empty)
            throw new Volo.Abp.BusinessException(SufiFinanceErrorCodes.AccountingFiscalPeriodNotOpen);
        var year = await _years.FindByPeriodIdAsync(entry.FiscalPeriodId)
            ?? throw new Volo.Abp.BusinessException(SufiFinanceErrorCodes.AccountingFiscalPeriodNotOpen);
        var period = year.GetPeriod(entry.FiscalPeriodId);
        if (period.Status != FiscalPeriodStatus.Open)
            throw new Volo.Abp.BusinessException(SufiFinanceErrorCodes.AccountingFiscalPeriodNotOpen);
        EnsureDateInPeriod(entry.EntryDate, period);
        entry.Post(Clock.Now);
        return Map(await _entries.UpdateAsync(entry, autoSave: true));
    }

    public async Task<JournalEntryDto> GetAsync(Guid id) =>
        Map(await _entries.GetAsync(id, includeDetails: true));

    private static void EnsureDateInPeriod(DateTime date, FiscalPeriod period)
    {
        if (date < period.StartDate || date > period.EndDate)
            throw new Volo.Abp.BusinessException(SufiFinanceErrorCodes.AccountingEntryDateOutsideFiscalPeriod);
    }

    private static JournalEntryDto Map(JournalEntry entity) => new()
    {
        Id = entity.Id, JournalId = entity.JournalId, FiscalPeriodId = entity.FiscalPeriodId,
        EntryNumber = entity.EntryNumber, EntryDate = entity.EntryDate,
        CurrencyCode = entity.CurrencyCode, BaseCurrencyCode = entity.BaseCurrencyCode,
        Description = entity.Description, Status = entity.Status, PostedAt = entity.PostedAt,
        ReversalOfEntryId = entity.ReversalOfEntryId, SourceReference = entity.SourceReference,
        Lines = entity.Lines.Select(line => new JournalEntryLineDto
        {
            Id = line.Id, JournalEntryId = line.JournalEntryId, AccountId = line.AccountId,
            DebitAmount = line.DebitAmount, CreditAmount = line.CreditAmount,
            BaseDebitAmount = line.BaseDebitAmount, BaseCreditAmount = line.BaseCreditAmount,
            CurrencyCode = line.CurrencyCode, BaseCurrencyCode = line.BaseCurrencyCode,
            Description = line.Description, Dimensions = line.Dimensions.ToList()
        }).ToList()
    };
}
