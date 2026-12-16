using System.Linq.Dynamic.Core;
using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiFinance.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiFinance.Currencies;

public class EfCoreSufiFinanceCurrencyRepository
    : EfCoreRepository<ISufiFinanceDbContext, Currency, Guid>, ISufiFinanceCurrencyRepository
{
    public EfCoreSufiFinanceCurrencyRepository(IDbContextProvider<ISufiFinanceDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<Currency?> FindByCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();
        return await (await GetDbSetAsync())
            .FirstOrDefaultAsync(currency => currency.Code == normalizedCode, cancellationToken);
    }

    public virtual async Task<List<Currency>> GetListAsync(
        string? filter,
        int skipCount,
        int maxResultCount,
        string sorting,
        CancellationToken cancellationToken = default)
    {
        return await ApplyFilter(await GetQueryableAsync(), filter)
            .OrderBy(NormalizeSorting(sorting))
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(cancellationToken);
    }

    public virtual async Task<long> GetCountAsync(
        string? filter,
        CancellationToken cancellationToken = default)
    {
        return await ApplyFilter(await GetQueryableAsync(), filter)
            .LongCountAsync(cancellationToken);
    }

    public virtual async Task<bool> IsReferencedAsBaseUnitAsync(
        string code,
        Guid exceptId,
        CancellationToken cancellationToken = default)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();
        return await (await GetQueryableAsync())
            .AnyAsync(
                currency => currency.Id != exceptId && currency.BaseUnitCode == normalizedCode,
                cancellationToken);
    }

    protected virtual IQueryable<Currency> ApplyFilter(IQueryable<Currency> query, string? filter)
    {
        if (string.IsNullOrWhiteSpace(filter))
        {
            return query;
        }

        var normalizedFilter = filter.Trim();
        return query.Where(currency =>
            currency.Code.Contains(normalizedFilter) ||
            currency.Name.Contains(normalizedFilter) ||
            currency.Symbol.Contains(normalizedFilter));
    }

    protected virtual string NormalizeSorting(string sorting)
    {
        return string.IsNullOrWhiteSpace(sorting) ? nameof(Currency.Code) : sorting;
    }
}
