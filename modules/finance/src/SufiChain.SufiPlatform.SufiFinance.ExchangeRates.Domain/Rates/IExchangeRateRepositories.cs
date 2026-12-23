using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates;

public interface IExchangeRateRepository : IRepository<ExchangeRate, Guid>
{
    Task<List<ExchangeRate>> GetCandidatesAsync(string fromCurrency, string toCurrency,
        CancellationToken cancellationToken = default);
    Task<List<ExchangeRate>> GetActiveListAsync(CancellationToken cancellationToken = default);
    Task<List<ExchangeRate>> GetListAsync(string? filter, string? fromCurrency, string? toCurrency,
        bool? isManual, int skipCount, int maxResultCount, bool? isFresh = null, DateTime? asOf = null,
        CancellationToken cancellationToken = default);
    Task<long> GetCountAsync(string? filter, string? fromCurrency, string? toCurrency,
        bool? isManual, bool? isFresh = null, DateTime? asOf = null, CancellationToken cancellationToken = default);
}

public interface IExchangeProviderConfigRepository : IRepository<ExchangeProviderConfig, Guid>
{
    Task<ExchangeProviderConfig?> FindByKeyAsync(string providerKey, CancellationToken cancellationToken = default);
    Task<List<ExchangeProviderConfig>> GetActiveAsync(CancellationToken cancellationToken = default);
}

public interface IConversionQuoteRepository : IRepository<ConversionQuote, Guid>
{
}
