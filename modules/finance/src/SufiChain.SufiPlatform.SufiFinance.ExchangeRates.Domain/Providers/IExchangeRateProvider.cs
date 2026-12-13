namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates;

public record ExchangeProviderRate(string FromCurrency, string ToCurrency, decimal Rate, DateTime ObservedAt);

public interface IExchangeRateProvider
{
    ExchangeProviderKind Kind { get; }
    Task<bool> TestAsync(ExchangeProviderConfig config, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ExchangeProviderRate>> GetRatesAsync(ExchangeProviderConfig config,
        CancellationToken cancellationToken = default);
}
