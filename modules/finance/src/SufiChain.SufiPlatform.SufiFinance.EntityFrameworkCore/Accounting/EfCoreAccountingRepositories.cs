using System.Linq.Dynamic.Core;
using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiFinance.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

public class EfCoreChartOfAccountsRepository
    : EfCoreRepository<ISufiFinanceDbContext, ChartOfAccounts, Guid>, IChartOfAccountsRepository
{
    public EfCoreChartOfAccountsRepository(IDbContextProvider<ISufiFinanceDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<List<ChartOfAccounts>> GetListAsync(
        string? filter, int skipCount, int maxResultCount, string sorting,
        CancellationToken cancellationToken = default)
    {
        return await ApplyFilter(await GetQueryableAsync(), filter)
            .Include(item => item.Accounts)
            .OrderBy(string.IsNullOrWhiteSpace(sorting) ? nameof(ChartOfAccounts.Name) : sorting)
            .Skip(skipCount).Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<long> GetCountAsync(string? filter, CancellationToken cancellationToken = default) =>
        await ApplyFilter(await GetQueryableAsync(), filter)
            .LongCountAsync(GetCancellationToken(cancellationToken));

    public override async Task<IQueryable<ChartOfAccounts>> WithDetailsAsync() =>
        (await GetQueryableAsync()).Include(item => item.Accounts);

    private static IQueryable<ChartOfAccounts> ApplyFilter(IQueryable<ChartOfAccounts> query, string? filter) =>
        string.IsNullOrWhiteSpace(filter)
            ? query
            : query.Where(item => item.Name.Contains(filter!));
}

public class EfCoreDimensionRepository
    : EfCoreRepository<ISufiFinanceDbContext, Dimension, Guid>, IDimensionRepository
{
    public EfCoreDimensionRepository(IDbContextProvider<ISufiFinanceDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<Dimension?> FindByCodeAsync(string code, CancellationToken cancellationToken = default) =>
        await (await GetQueryableAsync())
            .FirstOrDefaultAsync(item => item.Code == code.Trim().ToUpperInvariant(),
                GetCancellationToken(cancellationToken));

    public virtual async Task<List<Dimension>> GetListAsync(
        string? filter, int skipCount, int maxResultCount, string sorting,
        CancellationToken cancellationToken = default) =>
        await ApplyFilter(await GetQueryableAsync(), filter)
            .OrderBy(string.IsNullOrWhiteSpace(sorting) ? nameof(Dimension.Code) : sorting)
            .Skip(skipCount).Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));

    public virtual async Task<long> GetCountAsync(string? filter, CancellationToken cancellationToken = default) =>
        await ApplyFilter(await GetQueryableAsync(), filter)
            .LongCountAsync(GetCancellationToken(cancellationToken));

    public override async Task<IQueryable<Dimension>> WithDetailsAsync() =>
        (await GetQueryableAsync()).Include(item => item.Values);

    private static IQueryable<Dimension> ApplyFilter(IQueryable<Dimension> query, string? filter) =>
        string.IsNullOrWhiteSpace(filter)
            ? query
            : query.Where(item => item.Code.Contains(filter!) || item.Name.Contains(filter!));
}

public class EfCoreFiscalYearRepository
    : EfCoreRepository<ISufiFinanceDbContext, FiscalYear, Guid>, IFiscalYearRepository
{
    public EfCoreFiscalYearRepository(IDbContextProvider<ISufiFinanceDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<FiscalYear?> FindByPeriodIdAsync(
        Guid fiscalPeriodId,
        CancellationToken cancellationToken = default) =>
        await (await GetQueryableAsync())
            .Include(item => item.Periods)
            .FirstOrDefaultAsync(
                item => item.Periods.Any(period => period.Id == fiscalPeriodId),
                GetCancellationToken(cancellationToken));

    public virtual async Task<List<FiscalYear>> GetListAsync(
        string? filter, int skipCount, int maxResultCount, string sorting,
        CancellationToken cancellationToken = default) =>
        await ApplyFilter(await GetQueryableAsync(), filter)
            .OrderBy(string.IsNullOrWhiteSpace(sorting) ? nameof(FiscalYear.StartDate) : sorting)
            .Skip(skipCount).Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));

    public virtual async Task<long> GetCountAsync(string? filter, CancellationToken cancellationToken = default) =>
        await ApplyFilter(await GetQueryableAsync(), filter)
            .LongCountAsync(GetCancellationToken(cancellationToken));

    public override async Task<IQueryable<FiscalYear>> WithDetailsAsync() =>
        (await GetQueryableAsync()).Include(item => item.Periods);

    private static IQueryable<FiscalYear> ApplyFilter(IQueryable<FiscalYear> query, string? filter) =>
        string.IsNullOrWhiteSpace(filter)
            ? query
            : query.Where(item => item.Name.Contains(filter!));
}

public class EfCoreJournalRepository
    : EfCoreRepository<ISufiFinanceDbContext, Journal, Guid>, IJournalRepository
{
    public EfCoreJournalRepository(IDbContextProvider<ISufiFinanceDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<Journal?> FindByCodeAsync(string code, CancellationToken cancellationToken = default) =>
        await (await GetQueryableAsync())
            .FirstOrDefaultAsync(item => item.Code == code.Trim().ToUpperInvariant(),
                GetCancellationToken(cancellationToken));

    public virtual async Task<List<Journal>> GetListAsync(
        string? filter, int skipCount, int maxResultCount, string sorting,
        CancellationToken cancellationToken = default) =>
        await ApplyFilter(await GetQueryableAsync(), filter)
            .OrderBy(string.IsNullOrWhiteSpace(sorting) ? nameof(Journal.Code) : sorting)
            .Skip(skipCount).Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));

    public virtual async Task<long> GetCountAsync(string? filter, CancellationToken cancellationToken = default) =>
        await ApplyFilter(await GetQueryableAsync(), filter)
            .LongCountAsync(GetCancellationToken(cancellationToken));

    private static IQueryable<Journal> ApplyFilter(IQueryable<Journal> query, string? filter) =>
        string.IsNullOrWhiteSpace(filter)
            ? query
            : query.Where(item => item.Code.Contains(filter!) || item.Name.Contains(filter!));
}

public class EfCoreJournalEntryRepository
    : EfCoreRepository<ISufiFinanceDbContext, JournalEntry, Guid>, IJournalEntryRepository
{
    public EfCoreJournalEntryRepository(IDbContextProvider<ISufiFinanceDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<JournalEntry?> FindBySourceAsync(
        string sourceType,
        string sourceId,
        CancellationToken cancellationToken = default)
    {
        var normalizedType = sourceType.Trim();
        var normalizedId = sourceId.Trim();
        return await (await GetQueryableAsync())
            .FirstOrDefaultAsync(item =>
                item.SourceReference.SourceType == normalizedType &&
                item.SourceReference.SourceId == normalizedId,
                GetCancellationToken(cancellationToken));
    }

    public override async Task<IQueryable<JournalEntry>> WithDetailsAsync() =>
        (await GetQueryableAsync()).Include(item => item.Lines);
}

public class EfCoreGeneralLedgerRepository
    : EfCoreRepository<ISufiFinanceDbContext, JournalEntry, Guid>, IGeneralLedgerRepository
{
    public EfCoreGeneralLedgerRepository(IDbContextProvider<ISufiFinanceDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<List<GeneralLedgerAccountBalance>> GetAccountBalancesAsync(
        GeneralLedgerQuery query,
        int skipCount,
        int maxResultCount,
        string sorting,
        CancellationToken cancellationToken = default)
    {
        var rows = await LoadRowsAsync(query, cancellationToken);
        var accounts = rows
            .GroupBy(item => new
            {
                item.AccountId,
                item.ChartOfAccountsId,
                item.AccountCode,
                item.AccountName,
                item.AccountType,
                item.CurrencyCode,
                item.BaseCurrencyCode
            })
            .Select(group => new GeneralLedgerAccountBalance(
                group.Key.AccountId,
                group.Key.ChartOfAccountsId,
                group.Key.AccountCode,
                group.Key.AccountName,
                group.Key.AccountType,
                group.Key.CurrencyCode,
                group.Key.BaseCurrencyCode,
                group.Sum(item => item.DebitAmount),
                group.Sum(item => item.CreditAmount),
                group.Sum(item => item.BaseDebitAmount),
                group.Sum(item => item.BaseCreditAmount)))
            .ToList();

        return ApplyBalanceSorting(accounts, sorting)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToList();
    }

    public async Task<long> GetAccountBalanceCountAsync(
        GeneralLedgerQuery query,
        CancellationToken cancellationToken = default)
    {
        var rows = await LoadRowsAsync(query, cancellationToken);
        return rows
            .Select(item => new
            {
                item.AccountId,
                item.CurrencyCode,
                item.BaseCurrencyCode
            })
            .Distinct()
            .LongCount();
    }

    public async Task<GeneralLedgerTotals> GetTotalsAsync(
        GeneralLedgerQuery query,
        CancellationToken cancellationToken = default)
    {
        var rows = await LoadRowsAsync(query, cancellationToken);
        return new GeneralLedgerTotals(
            rows.Sum(item => item.DebitAmount),
            rows.Sum(item => item.CreditAmount),
            rows.Sum(item => item.BaseDebitAmount),
            rows.Sum(item => item.BaseCreditAmount));
    }

    public async Task<List<GeneralLedgerLine>> GetLinesAsync(
        GeneralLedgerQuery query,
        int skipCount,
        int maxResultCount,
        string sorting,
        CancellationToken cancellationToken = default)
    {
        var rows = await LoadRowsAsync(query, cancellationToken);
        return ApplyLineSorting(rows.Select(item => item.Line).ToList(), sorting)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToList();
    }

    public async Task<long> GetLineCountAsync(
        GeneralLedgerQuery query,
        CancellationToken cancellationToken = default) =>
        (await LoadRowsAsync(query, cancellationToken)).Count;

    private async Task<List<LedgerRow>> LoadRowsAsync(
        GeneralLedgerQuery query,
        CancellationToken cancellationToken)
    {
        var entriesQuery = (await GetQueryableAsync())
            .AsNoTracking()
            .Include(item => item.Lines)
            .ThenInclude(line => line.Dimensions)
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

        var entries = await entriesQuery.ToListAsync(GetCancellationToken(cancellationToken));
        var accountIds = entries.SelectMany(item => item.Lines).Select(item => item.AccountId).Distinct().ToList();
        var dbContext = await GetDbContextAsync();
        var accounts = await dbContext.Accounts
            .AsNoTracking()
            .Where(item => accountIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, GetCancellationToken(cancellationToken));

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
                    account.Id,
                    account.ChartOfAccountsId,
                    account.Code,
                    account.Name,
                    account.Type,
                    line.CurrencyCode,
                    line.BaseCurrencyCode,
                    line.DebitAmount,
                    line.CreditAmount,
                    line.BaseDebitAmount,
                    line.BaseCreditAmount,
                    new GeneralLedgerLine(
                        entry.Id,
                        line.Id,
                        account.Id,
                        account.ChartOfAccountsId,
                        entry.JournalId,
                        entry.FiscalPeriodId,
                        entry.EntryNumber,
                        entry.EntryDate,
                        entry.PostedAt ?? entry.EntryDate,
                        line.CurrencyCode,
                        line.BaseCurrencyCode,
                        line.DebitAmount,
                        line.CreditAmount,
                        line.BaseDebitAmount,
                        line.BaseCreditAmount,
                        entry.SourceReference.SourceType,
                        entry.SourceReference.SourceId,
                        entry.SourceReference.SourceEventId,
                        line.Description ?? entry.Description)));
            }
        }

        return rows;
    }

    private static IEnumerable<GeneralLedgerAccountBalance> ApplyBalanceSorting(
        IEnumerable<GeneralLedgerAccountBalance> items,
        string? sorting)
    {
        sorting = string.IsNullOrWhiteSpace(sorting) ? "accountcode" : sorting;
        var descending = sorting.EndsWith(" desc", StringComparison.OrdinalIgnoreCase);
        var field = sorting.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.ToLowerInvariant();
        return field switch
        {
            "accountcode" => descending ? items.OrderByDescending(item => item.AccountCode) : items.OrderBy(item => item.AccountCode),
            "accountname" => descending ? items.OrderByDescending(item => item.AccountName) : items.OrderBy(item => item.AccountName),
            "balance" => descending ? items.OrderByDescending(item => item.Balance) : items.OrderBy(item => item.Balance),
            "basebalance" => descending ? items.OrderByDescending(item => item.BaseBalance) : items.OrderBy(item => item.BaseBalance),
            _ => items.OrderBy(item => item.AccountCode)
        };
    }

    private static IEnumerable<GeneralLedgerLine> ApplyLineSorting(
        IEnumerable<GeneralLedgerLine> items,
        string? sorting)
    {
        sorting = string.IsNullOrWhiteSpace(sorting) ? "entrydate desc" : sorting;
        var descending = sorting.EndsWith(" desc", StringComparison.OrdinalIgnoreCase);
        var field = sorting.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.ToLowerInvariant();
        return field switch
        {
            "entrydate" => descending ? items.OrderByDescending(item => item.EntryDate) : items.OrderBy(item => item.EntryDate),
            "entrynumber" => descending ? items.OrderByDescending(item => item.EntryNumber) : items.OrderBy(item => item.EntryNumber),
            "postedat" => descending ? items.OrderByDescending(item => item.PostedAt) : items.OrderBy(item => item.PostedAt),
            _ => items.OrderByDescending(item => item.EntryDate).ThenBy(item => item.EntryNumber)
        };
    }

    private sealed record LedgerRow(
        Guid AccountId,
        Guid ChartOfAccountsId,
        string AccountCode,
        string AccountName,
        AccountType AccountType,
        string CurrencyCode,
        string BaseCurrencyCode,
        decimal DebitAmount,
        decimal CreditAmount,
        decimal BaseDebitAmount,
        decimal BaseCreditAmount,
        GeneralLedgerLine Line);
}

public class EfCorePostingRuleRepository
    : EfCoreRepository<ISufiFinanceDbContext, PostingRule, Guid>, IPostingRuleRepository
{
    public EfCorePostingRuleRepository(IDbContextProvider<ISufiFinanceDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<PostingRule?> FindByRuleKeyAsync(
        string ruleKey,
        CancellationToken cancellationToken = default) =>
        await (await GetQueryableAsync())
            .FirstOrDefaultAsync(item => item.RuleKey == ruleKey.Trim().ToUpperInvariant(),
                GetCancellationToken(cancellationToken));

    public override async Task<IQueryable<PostingRule>> WithDetailsAsync() =>
        (await GetQueryableAsync()).Include(item => item.Lines);
}
