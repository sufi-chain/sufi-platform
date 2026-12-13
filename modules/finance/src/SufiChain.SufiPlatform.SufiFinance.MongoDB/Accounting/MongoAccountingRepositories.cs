using System.Linq.Dynamic.Core;
using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiFinance.MongoDB;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

public class MongoChartOfAccountsRepository
    : MongoDbRepository<ISufiFinanceMongoDbContext, ChartOfAccounts, Guid>, IChartOfAccountsRepository
{
    public MongoChartOfAccountsRepository(IMongoDbContextProvider<ISufiFinanceMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<List<ChartOfAccounts>> GetListAsync(
        string? filter, int skipCount, int maxResultCount, string sorting,
        CancellationToken cancellationToken = default) =>
        await ApplyFilter(await GetQueryableAsync(cancellationToken), filter)
            .OrderBy(string.IsNullOrWhiteSpace(sorting) ? nameof(ChartOfAccounts.Name) : sorting)
            .Skip(skipCount).Take(maxResultCount)
            .ToListAsync(cancellationToken);

    public virtual async Task<long> GetCountAsync(string? filter, CancellationToken cancellationToken = default) =>
        await ApplyFilter(await GetQueryableAsync(cancellationToken), filter).LongCountAsync(cancellationToken);

    private static IQueryable<ChartOfAccounts> ApplyFilter(IQueryable<ChartOfAccounts> query, string? filter) =>
        string.IsNullOrWhiteSpace(filter) ? query : query.Where(item => item.Name.Contains(filter!));
}

public class MongoDimensionRepository
    : MongoDbRepository<ISufiFinanceMongoDbContext, Dimension, Guid>, IDimensionRepository
{
    public MongoDimensionRepository(IMongoDbContextProvider<ISufiFinanceMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<Dimension?> FindByCodeAsync(string code, CancellationToken cancellationToken = default) =>
        await (await GetQueryableAsync(cancellationToken))
            .FirstOrDefaultAsync(item => item.Code == code.Trim().ToUpperInvariant(), cancellationToken);

    public virtual async Task<List<Dimension>> GetListAsync(
        string? filter, int skipCount, int maxResultCount, string sorting,
        CancellationToken cancellationToken = default) =>
        await ApplyFilter(await GetQueryableAsync(cancellationToken), filter)
            .OrderBy(string.IsNullOrWhiteSpace(sorting) ? nameof(Dimension.Code) : sorting)
            .Skip(skipCount).Take(maxResultCount)
            .ToListAsync(cancellationToken);

    public virtual async Task<long> GetCountAsync(string? filter, CancellationToken cancellationToken = default) =>
        await ApplyFilter(await GetQueryableAsync(cancellationToken), filter).LongCountAsync(cancellationToken);

    private static IQueryable<Dimension> ApplyFilter(IQueryable<Dimension> query, string? filter) =>
        string.IsNullOrWhiteSpace(filter)
            ? query
            : query.Where(item => item.Code.Contains(filter!) || item.Name.Contains(filter!));
}

public class MongoFiscalYearRepository
    : MongoDbRepository<ISufiFinanceMongoDbContext, FiscalYear, Guid>, IFiscalYearRepository
{
    public MongoFiscalYearRepository(IMongoDbContextProvider<ISufiFinanceMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<FiscalYear?> FindByPeriodIdAsync(Guid fiscalPeriodId, CancellationToken cancellationToken = default) =>
        await (await GetQueryableAsync(cancellationToken))
            .Where(item => item.Periods.Any(period => period.Id == fiscalPeriodId))
            .FirstOrDefaultAsync(cancellationToken);

    public virtual async Task<List<FiscalYear>> GetListAsync(
        string? filter, int skipCount, int maxResultCount, string sorting,
        CancellationToken cancellationToken = default) =>
        await ApplyFilter(await GetQueryableAsync(cancellationToken), filter)
            .OrderBy(string.IsNullOrWhiteSpace(sorting) ? nameof(FiscalYear.StartDate) : sorting)
            .Skip(skipCount).Take(maxResultCount)
            .ToListAsync(cancellationToken);

    public virtual async Task<long> GetCountAsync(string? filter, CancellationToken cancellationToken = default) =>
        await ApplyFilter(await GetQueryableAsync(cancellationToken), filter).LongCountAsync(cancellationToken);

    private static IQueryable<FiscalYear> ApplyFilter(IQueryable<FiscalYear> query, string? filter) =>
        string.IsNullOrWhiteSpace(filter) ? query : query.Where(item => item.Name.Contains(filter!));
}

public class MongoJournalRepository
    : MongoDbRepository<ISufiFinanceMongoDbContext, Journal, Guid>, IJournalRepository
{
    public MongoJournalRepository(IMongoDbContextProvider<ISufiFinanceMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<Journal?> FindByCodeAsync(string code, CancellationToken cancellationToken = default) =>
        await (await GetQueryableAsync(cancellationToken))
            .FirstOrDefaultAsync(item => item.Code == code.Trim().ToUpperInvariant(), cancellationToken);

    public virtual async Task<List<Journal>> GetListAsync(
        string? filter, int skipCount, int maxResultCount, string sorting,
        CancellationToken cancellationToken = default) =>
        await ApplyFilter(await GetQueryableAsync(cancellationToken), filter)
            .OrderBy(string.IsNullOrWhiteSpace(sorting) ? nameof(Journal.Code) : sorting)
            .Skip(skipCount).Take(maxResultCount)
            .ToListAsync(cancellationToken);

    public virtual async Task<long> GetCountAsync(string? filter, CancellationToken cancellationToken = default) =>
        await ApplyFilter(await GetQueryableAsync(cancellationToken), filter).LongCountAsync(cancellationToken);

    private static IQueryable<Journal> ApplyFilter(IQueryable<Journal> query, string? filter) =>
        string.IsNullOrWhiteSpace(filter)
            ? query
            : query.Where(item => item.Code.Contains(filter!) || item.Name.Contains(filter!));
}

public class MongoJournalEntryRepository
    : MongoDbRepository<ISufiFinanceMongoDbContext, JournalEntry, Guid>, IJournalEntryRepository
{
    public MongoJournalEntryRepository(IMongoDbContextProvider<ISufiFinanceMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<JournalEntry?> FindBySourceAsync(
        string sourceType, string sourceId, CancellationToken cancellationToken = default)
    {
        var normalizedType = sourceType.Trim();
        var normalizedId = sourceId.Trim();
        return await (await GetQueryableAsync(cancellationToken))
            .FirstOrDefaultAsync(item =>
                item.SourceReference.SourceType == normalizedType &&
                item.SourceReference.SourceId == normalizedId, cancellationToken);
    }
}

public class MongoPostingRuleRepository
    : MongoDbRepository<ISufiFinanceMongoDbContext, PostingRule, Guid>, IPostingRuleRepository
{
    public MongoPostingRuleRepository(IMongoDbContextProvider<ISufiFinanceMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<PostingRule?> FindByRuleKeyAsync(string ruleKey, CancellationToken cancellationToken = default) =>
        await (await GetQueryableAsync(cancellationToken))
            .FirstOrDefaultAsync(item => item.RuleKey == ruleKey.Trim().ToUpperInvariant(), cancellationToken);
}

public class MongoGeneralLedgerRepository : IGeneralLedgerRepository, ITransientDependency
{
    private readonly IJournalEntryRepository _entries;
    private readonly IChartOfAccountsRepository _charts;

    public MongoGeneralLedgerRepository(IJournalEntryRepository entries, IChartOfAccountsRepository charts)
    {
        _entries = entries;
        _charts = charts;
    }

    public async Task<List<GeneralLedgerAccountBalance>> GetAccountBalancesAsync(
        GeneralLedgerQuery query, int skipCount, int maxResultCount, string sorting,
        CancellationToken cancellationToken = default)
    {
        var rows = await LoadRowsAsync(query, cancellationToken);
        var accounts = rows
            .GroupBy(item => new { item.AccountId, item.ChartOfAccountsId, item.AccountCode, item.AccountName, item.AccountType, item.CurrencyCode, item.BaseCurrencyCode })
            .Select(group => new GeneralLedgerAccountBalance(
                group.Key.AccountId, group.Key.ChartOfAccountsId, group.Key.AccountCode, group.Key.AccountName,
                group.Key.AccountType, group.Key.CurrencyCode, group.Key.BaseCurrencyCode,
                group.Sum(item => item.DebitAmount), group.Sum(item => item.CreditAmount),
                group.Sum(item => item.BaseDebitAmount), group.Sum(item => item.BaseCreditAmount)))
            .ToList();
        return ApplyBalanceSorting(accounts, sorting).Skip(skipCount).Take(maxResultCount).ToList();
    }

    public async Task<long> GetAccountBalanceCountAsync(GeneralLedgerQuery query, CancellationToken cancellationToken = default)
    {
        var rows = await LoadRowsAsync(query, cancellationToken);
        return rows.Select(item => new { item.AccountId, item.CurrencyCode, item.BaseCurrencyCode }).Distinct().LongCount();
    }

    public async Task<GeneralLedgerTotals> GetTotalsAsync(GeneralLedgerQuery query, CancellationToken cancellationToken = default)
    {
        var rows = await LoadRowsAsync(query, cancellationToken);
        return new GeneralLedgerTotals(
            rows.Sum(item => item.DebitAmount), rows.Sum(item => item.CreditAmount),
            rows.Sum(item => item.BaseDebitAmount), rows.Sum(item => item.BaseCreditAmount));
    }

    public async Task<List<GeneralLedgerLine>> GetLinesAsync(
        GeneralLedgerQuery query, int skipCount, int maxResultCount, string sorting,
        CancellationToken cancellationToken = default) =>
        ApplyLineSorting((await LoadRowsAsync(query, cancellationToken)).Select(item => item.Line), sorting)
            .Skip(skipCount).Take(maxResultCount).ToList();

    public async Task<long> GetLineCountAsync(GeneralLedgerQuery query, CancellationToken cancellationToken = default) =>
        (await LoadRowsAsync(query, cancellationToken)).Count;

    private async Task<List<LedgerRow>> LoadRowsAsync(GeneralLedgerQuery query, CancellationToken cancellationToken)
    {
        var entriesQuery = (await _entries.GetQueryableAsync())
            .Where(item => item.Status == JournalEntryStatus.Posted);
        if (query.FiscalPeriodId.HasValue)
            entriesQuery = entriesQuery.Where(item => item.FiscalPeriodId == query.FiscalPeriodId.Value);
        if (query.FromDate.HasValue)
            entriesQuery = entriesQuery.Where(item => item.EntryDate >= query.FromDate.Value);
        if (query.ToDate.HasValue)
            entriesQuery = entriesQuery.Where(item => item.EntryDate <= query.ToDate.Value);
        if (!string.IsNullOrWhiteSpace(query.CurrencyCode))
            entriesQuery = entriesQuery.Where(item => item.CurrencyCode == query.CurrencyCode!.Trim().ToUpperInvariant());
        if (!string.IsNullOrWhiteSpace(query.BaseCurrencyCode))
            entriesQuery = entriesQuery.Where(item => item.BaseCurrencyCode == query.BaseCurrencyCode!.Trim().ToUpperInvariant());

        var entries = await entriesQuery.ToListAsync(cancellationToken);
        var accounts = (await (await _charts.GetQueryableAsync()).ToListAsync(cancellationToken))
            .SelectMany(chart => chart.Accounts)
            .ToDictionary(account => account.Id);

        var rows = new List<LedgerRow>();
        foreach (var entry in entries)
        {
            foreach (var line in entry.Lines)
            {
                if (!accounts.TryGetValue(line.AccountId, out var account))
                    continue;
                if (query.AccountId.HasValue && query.AccountId.Value != line.AccountId)
                    continue;
                if (query.ChartOfAccountsId.HasValue && query.ChartOfAccountsId.Value != account.ChartOfAccountsId)
                    continue;
                if (query.DimensionId.HasValue &&
                    !line.Dimensions.Any(item => item.DimensionId == query.DimensionId.Value &&
                        (!query.DimensionValueId.HasValue || item.ValueId == query.DimensionValueId.Value)))
                    continue;

                rows.Add(new LedgerRow(
                    account.Id, account.ChartOfAccountsId, account.Code, account.Name, account.Type,
                    line.CurrencyCode, line.BaseCurrencyCode, line.DebitAmount, line.CreditAmount,
                    line.BaseDebitAmount, line.BaseCreditAmount,
                    new GeneralLedgerLine(
                        entry.Id, line.Id, account.Id, account.ChartOfAccountsId, entry.JournalId, entry.FiscalPeriodId,
                        entry.EntryNumber, entry.EntryDate, entry.PostedAt ?? entry.EntryDate,
                        line.CurrencyCode, line.BaseCurrencyCode, line.DebitAmount, line.CreditAmount,
                        line.BaseDebitAmount, line.BaseCreditAmount, entry.SourceReference.SourceType,
                        entry.SourceReference.SourceId, entry.SourceReference.SourceEventId,
                        line.Description ?? entry.Description)));
            }
        }

        return rows;
    }

    private static IEnumerable<GeneralLedgerAccountBalance> ApplyBalanceSorting(
        IEnumerable<GeneralLedgerAccountBalance> items, string? sorting)
    {
        sorting = string.IsNullOrWhiteSpace(sorting) ? "accountcode" : sorting;
        var descending = sorting.EndsWith(" desc", StringComparison.OrdinalIgnoreCase);
        var field = sorting.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.ToLowerInvariant();
        return field switch
        {
            "accountname" => descending ? items.OrderByDescending(item => item.AccountName) : items.OrderBy(item => item.AccountName),
            "balance" => descending ? items.OrderByDescending(item => item.Balance) : items.OrderBy(item => item.Balance),
            "basebalance" => descending ? items.OrderByDescending(item => item.BaseBalance) : items.OrderBy(item => item.BaseBalance),
            _ => descending ? items.OrderByDescending(item => item.AccountCode) : items.OrderBy(item => item.AccountCode)
        };
    }

    private static IEnumerable<GeneralLedgerLine> ApplyLineSorting(IEnumerable<GeneralLedgerLine> items, string? sorting)
    {
        sorting = string.IsNullOrWhiteSpace(sorting) ? "entrydate desc" : sorting;
        var descending = sorting.EndsWith(" desc", StringComparison.OrdinalIgnoreCase);
        var field = sorting.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.ToLowerInvariant();
        return field switch
        {
            "entrynumber" => descending ? items.OrderByDescending(item => item.EntryNumber) : items.OrderBy(item => item.EntryNumber),
            "postedat" => descending ? items.OrderByDescending(item => item.PostedAt) : items.OrderBy(item => item.PostedAt),
            "entrydate" => descending ? items.OrderByDescending(item => item.EntryDate) : items.OrderBy(item => item.EntryDate),
            _ => items.OrderByDescending(item => item.EntryDate).ThenBy(item => item.EntryNumber)
        };
    }

    private sealed record LedgerRow(
        Guid AccountId, Guid ChartOfAccountsId, string AccountCode, string AccountName, AccountType AccountType,
        string CurrencyCode, string BaseCurrencyCode, decimal DebitAmount, decimal CreditAmount,
        decimal BaseDebitAmount, decimal BaseCreditAmount, GeneralLedgerLine Line);
}
