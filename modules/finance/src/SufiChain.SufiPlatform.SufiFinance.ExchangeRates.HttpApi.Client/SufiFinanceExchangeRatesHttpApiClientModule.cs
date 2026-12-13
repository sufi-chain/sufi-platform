using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Http.Client;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates;

[DependsOn(
    typeof(SufiFinanceExchangeRatesApplicationContractsModule),
    typeof(SufiFinanceHttpApiClientModule),
    typeof(AbpHttpClientModule))]
public class SufiFinanceExchangeRatesHttpApiClientModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClientProxies(
            typeof(SufiFinanceExchangeRatesApplicationContractsModule).Assembly,
            SufiFinanceConsts.RemoteServiceName);
    }
}
