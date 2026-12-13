using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates;

public interface IExchangeRateProviderRegistry
{
    IExchangeRateProvider Get(ExchangeProviderKind kind);
}

public class ExchangeRateProviderRegistry : IExchangeRateProviderRegistry, ITransientDependency
{
    private readonly IReadOnlyDictionary<ExchangeProviderKind, IExchangeRateProvider> _providers;
    public ExchangeRateProviderRegistry(IEnumerable<IExchangeRateProvider> providers) =>
        _providers = providers.ToDictionary(provider => provider.Kind);

    public IExchangeRateProvider Get(ExchangeProviderKind kind) =>
        _providers.TryGetValue(kind, out var provider)
            ? provider
            : throw new Volo.Abp.BusinessException(SufiFinanceExchangeRatesErrorCodes.ProviderNotFound);
}
