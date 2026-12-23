using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates.MongoDB;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates;

public class MongoExchangeRateRepository
    : MongoDbRepository<ISufiFinanceExchangeRatesMongoDbContext, ExchangeRate, Guid>, IExchangeRateRepository
{
    public MongoExchangeRateRepository(
        IMongoDbContextProvider<ISufiFinanceExchangeRatesMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<List<ExchangeRate>> GetCandidatesAsync(
        string fromCurrency,
        string toCurrency,
        CancellationToken cancellationToken = default)
    {
        var from = ExchangeRate.Normalize(fromCurrency);
        var to = ExchangeRate.Normalize(toCurrency);
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .Where(rate => rate.IsActive &&
                           ((rate.FromCurrency == from && rate.ToCurrency == to) ||
                            (rate.FromCurrency == to && rate.ToCurrency == from)))
            .OrderByDescending(rate => rate.IsManual)
            .ThenBy(rate => rate.Priority)
            .ThenByDescending(rate => rate.ObservedAt)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<ExchangeRate>> GetActiveListAsync(
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .Where(rate => rate.IsActive)
            .OrderByDescending(rate => rate.IsManual)
            .ThenBy(rate => rate.Priority)
            .ThenByDescending(rate => rate.ObservedAt)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<ExchangeRate>> GetListAsync(
        string? filter,
        string? fromCurrency,
        string? toCurrency,
        bool? isManual,
        int skipCount,
        int maxResultCount,
        bool? isFresh = null,
        DateTime? asOf = null,
        CancellationToken cancellationToken = default)
    {
        return await ApplyFilters(
                await GetQueryableAsync(GetCancellationToken(cancellationToken)),
                filter, fromCurrency, toCurrency, isManual, isFresh, asOf)
            .OrderByDescending(rate => rate.ObservedAt)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<long> GetCountAsync(
        string? filter,
        string? fromCurrency,
        string? toCurrency,
        bool? isManual,
        bool? isFresh = null,
        DateTime? asOf = null,
        CancellationToken cancellationToken = default)
    {
        return await ApplyFilters(
                await GetQueryableAsync(GetCancellationToken(cancellationToken)),
                filter, fromCurrency, toCurrency, isManual, isFresh, asOf)
            .LongCountAsync(GetCancellationToken(cancellationToken));
    }

    protected virtual IQueryable<ExchangeRate> ApplyFilters(
        IQueryable<ExchangeRate> queryable,
        string? filter,
        string? fromCurrency,
        string? toCurrency,
        bool? isManual,
        bool? isFresh = null,
        DateTime? asOf = null)
    {
        var normalizedFrom = string.IsNullOrWhiteSpace(fromCurrency) ? null : ExchangeRate.Normalize(fromCurrency);
        var normalizedTo = string.IsNullOrWhiteSpace(toCurrency) ? null : ExchangeRate.Normalize(toCurrency);
        var freshnessAt = asOf ?? DateTime.MinValue;
        return queryable
            .WhereIf(!string.IsNullOrWhiteSpace(filter), rate =>
                rate.FromCurrency.Contains(filter!) ||
                rate.ToCurrency.Contains(filter!) ||
                rate.ProviderKey.Contains(filter!) ||
                (rate.Notes != null && rate.Notes.Contains(filter!)))
            .WhereIf(normalizedFrom != null, rate => rate.FromCurrency == normalizedFrom)
            .WhereIf(normalizedTo != null, rate => rate.ToCurrency == normalizedTo)
            .WhereIf(isManual.HasValue, rate => rate.IsManual == isManual)
            .WhereIf(isFresh == true, rate => rate.IsActive && rate.Rate > 0 && rate.ExpiresAt > freshnessAt)
            .WhereIf(isFresh == false, rate => !(rate.IsActive && rate.Rate > 0 && rate.ExpiresAt > freshnessAt));
    }
}

public class MongoExchangeProviderConfigRepository
    : MongoDbRepository<ISufiFinanceExchangeRatesMongoDbContext, ExchangeProviderConfig, Guid>,
        IExchangeProviderConfigRepository
{
    public MongoExchangeProviderConfigRepository(
        IMongoDbContextProvider<ISufiFinanceExchangeRatesMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<ExchangeProviderConfig?> FindByKeyAsync(
        string providerKey,
        CancellationToken cancellationToken = default)
    {
        var normalized = providerKey.Trim();
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .FirstOrDefaultAsync(
                config => config.ProviderKey == normalized,
                GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<ExchangeProviderConfig>> GetActiveAsync(
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .Where(config => config.IsActive)
            .OrderBy(config => config.Priority)
            .ThenBy(config => config.DisplayName)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}

public class MongoConversionQuoteRepository
    : MongoDbRepository<ISufiFinanceExchangeRatesMongoDbContext, ConversionQuote, Guid>, IConversionQuoteRepository
{
    public MongoConversionQuoteRepository(
        IMongoDbContextProvider<ISufiFinanceExchangeRatesMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }
}
