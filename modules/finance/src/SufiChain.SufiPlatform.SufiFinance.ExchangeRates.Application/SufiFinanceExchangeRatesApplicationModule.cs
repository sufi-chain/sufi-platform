using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiFinance.Currencies;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Permissions;
using Volo.Abp;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates;

[DependsOn(typeof(SufiFinanceExchangeRatesApplicationContractsModule), typeof(SufiFinanceExchangeRatesDomainModule),
    typeof(SufiFinanceApplicationModule), typeof(SufiChain.SufiPlatform.Ddd.SufiDddApplicationModule),
    typeof(AbpBackgroundWorkersModule))]
public class SufiFinanceExchangeRatesApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        // sufi-chain#483: exchange-rate pages use the currency picker, so their viewers may read active currencies.
        Configure<SufiFinanceCurrencyLookupOptions>(options => options.ReadPermissions.Add(SufiFinanceExchangeRatesPermissions.Default));
        context.Services.AddHttpClient();
        context.Services.AddTransient<IExchangeRateProvider, CoinGeckoExchangeRateProvider>();
        context.Services.AddTransient<IExchangeRateProvider, BinanceExchangeRateProvider>();
        context.Services.AddTransient<IExchangeRateProvider, CoinbaseExchangeRateProvider>();
        context.Services.AddTransient<IExchangeRateProvider, WallexExchangeRateProvider>();
        context.Services.AddTransient<IExchangeRateProvider, NobitexExchangeRateProvider>();
    }

    public override async Task OnApplicationInitializationAsync(ApplicationInitializationContext context) =>
        await context.AddBackgroundWorkerAsync<ExchangeRateRefreshWorker>();
}
