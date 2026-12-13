using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;

namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

/// <summary>
/// Input for an accounting posting generated from an integration event.
/// The source context supplies business facts; Accounting resolves tenant-owned
/// posting rules and never loads the source aggregate.
/// </summary>
public sealed record AccountingPostingRequest(
    string RuleKey,
    string SourceType,
    string SourceId,
    Guid? SourceEventId,
    decimal Amount,
    string CurrencyCode,
    DateTime EntryDate,
    string? Description);

public interface IAccountingPostingOrchestrator
{
    Task<Guid?> PostAsync(
        AccountingPostingRequest request,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Resolves a configured posting rule into a balanced, immediately posted
/// journal entry. This is intentionally an application seam; future versions
/// can replace chart/period discovery with an explicit tenant posting context.
/// </summary>
public sealed class AccountingPostingOrchestrator :
    IAccountingPostingOrchestrator,
    ITransientDependency
{
    private readonly IPostingRuleRepository _postingRules;
    private readonly IJournalRepository _journals;
    private readonly IChartOfAccountsRepository _charts;
    private readonly IFiscalYearRepository _fiscalYears;
    private readonly IJournalEntryRepository _entries;
    private readonly IGuidGenerator _guidGenerator;
    private readonly ICurrentTenant _currentTenant;
    private readonly IClock _clock;

    public AccountingPostingOrchestrator(
        IPostingRuleRepository postingRules,
        IJournalRepository journals,
        IChartOfAccountsRepository charts,
        IFiscalYearRepository fiscalYears,
        IJournalEntryRepository entries,
        IGuidGenerator guidGenerator,
        ICurrentTenant currentTenant,
        IClock clock)
    {
        _postingRules = postingRules;
        _journals = journals;
        _charts = charts;
        _fiscalYears = fiscalYears;
        _entries = entries;
        _guidGenerator = guidGenerator;
        _currentTenant = currentTenant;
        _clock = clock;
    }

    public async Task<Guid?> PostAsync(
        AccountingPostingRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Amount <= 0m)
            throw new BusinessException(SufiFinanceErrorCodes.AccountingPostingRuleInvalid)
                .WithData("Amount", request.Amount);

        var existing = await _entries.FindBySourceAsync(
            request.SourceType,
            request.SourceId,
            cancellationToken);
        if (existing is not null)
            return existing.Id;

        var rule = await _postingRules.FindByRuleKeyAsync(
            request.RuleKey,
            cancellationToken);
        if (rule is null || !rule.IsActive)
            throw new BusinessException(SufiFinanceErrorCodes.AccountingPostingRuleNotFound)
                .WithData("RuleKey", request.RuleKey);

        if (!string.Equals(rule.SourceType, request.SourceType, StringComparison.OrdinalIgnoreCase))
            throw new BusinessException(SufiFinanceErrorCodes.AccountingPostingRuleInvalid)
                .WithData("RuleKey", request.RuleKey)
                .WithData("ExpectedSourceType", rule.SourceType)
                .WithData("ActualSourceType", request.SourceType);

        var journal = await _journals.GetAsync(rule.JournalId);
        if (!journal.IsActive)
            throw new BusinessException(SufiFinanceErrorCodes.AccountingJournalInactive)
                .WithData("JournalId", journal.Id);

        var chart = await ResolveChartAsync(rule, cancellationToken);
        if (!string.Equals(
                request.CurrencyCode.Trim(),
                chart.BaseCurrencyCode,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingPostingRuleInvalid)
                .WithData("RuleKey", rule.RuleKey)
                .WithData("TransactionCurrency", request.CurrencyCode)
                .WithData("BaseCurrency", chart.BaseCurrencyCode)
                .WithData("Reason", "Exchange-rate resolution is required before cross-currency posting.");
        }

        var entryDate = request.EntryDate == default ? _clock.Now : request.EntryDate;
        var fiscalPeriod = await ResolveFiscalPeriodAsync(entryDate, cancellationToken);
        if (fiscalPeriod is null)
            throw new BusinessException(SufiFinanceErrorCodes.AccountingFiscalPeriodNotOpen)
                .WithData("EntryDate", request.EntryDate);

        var entry = new JournalEntry(
            _guidGenerator.Create(),
            _currentTenant.Id,
            journal.Id,
            fiscalPeriod.Value.Period.Id,
            BuildEntryNumber(request),
            entryDate,
            request.CurrencyCode,
            chart.BaseCurrencyCode,
            new AccountingSourceReference(
                request.SourceType,
                request.SourceId,
                request.SourceEventId),
            request.Description);

        foreach (var line in rule.Lines)
        {
            var amount = decimal.Round(
                request.Amount * line.AmountMultiplier,
                2,
                MidpointRounding.AwayFromZero);
            if (line.Side == PostingRuleSide.Debit)
            {
                entry.AddLine(
                    _guidGenerator.Create(),
                    line.AccountId,
                    amount,
                    0m,
                    amount,
                    0m);
            }
            else
            {
                entry.AddLine(
                    _guidGenerator.Create(),
                    line.AccountId,
                    0m,
                    amount,
                    0m,
                    amount);
            }
        }

        entry.Post(_clock.Now);
        await _entries.InsertAsync(
            entry,
            autoSave: true,
            cancellationToken: cancellationToken);
        return entry.Id;
    }

    private async Task<ChartOfAccounts> ResolveChartAsync(
        PostingRule rule,
        CancellationToken cancellationToken)
    {
        var charts = await _charts.GetListAsync(
            null,
            0,
            int.MaxValue,
            nameof(ChartOfAccounts.Name),
            cancellationToken);
        var accountIds = rule.Lines.Select(item => item.AccountId).ToHashSet();
        var matches = new List<ChartOfAccounts>();
        foreach (var chart in charts)
        {
            var detailed = await _charts.GetAsync(chart.Id, includeDetails: true);
            if (accountIds.IsSubsetOf(detailed.Accounts.Select(item => item.Id)))
                matches.Add(detailed);
        }

        return matches.Count switch
        {
            1 => matches[0],
            0 => throw new BusinessException(SufiFinanceErrorCodes.AccountingAccountNotFound)
                .WithData("RuleKey", rule.RuleKey),
            _ => throw new BusinessException(SufiFinanceErrorCodes.AccountingPostingRuleInvalid)
                .WithData("RuleKey", rule.RuleKey)
                .WithData("MatchingCharts", matches.Count)
        };
    }

    private async Task<(FiscalYear Year, FiscalPeriod Period)?> ResolveFiscalPeriodAsync(
        DateTime entryDate,
        CancellationToken cancellationToken)
    {
        var years = await _fiscalYears.GetListAsync(
            null,
            0,
            int.MaxValue,
            nameof(FiscalYear.StartDate),
            cancellationToken);
        foreach (var year in years)
        {
            var detailed = await _fiscalYears.GetAsync(year.Id, includeDetails: true);
            var period = detailed.Periods.FirstOrDefault(item =>
                item.Status == FiscalPeriodStatus.Open &&
                entryDate >= item.StartDate &&
                entryDate <= item.EndDate);
            if (period is not null)
                return (detailed, period);
        }

        return null;
    }

    private string BuildEntryNumber(AccountingPostingRequest request)
    {
        var suffix = request.SourceEventId.HasValue && request.SourceEventId.Value != Guid.Empty
            ? request.SourceEventId.Value.ToString("N")
            : _guidGenerator.Create().ToString("N");
        return $"EVT-{suffix}";
    }
}
