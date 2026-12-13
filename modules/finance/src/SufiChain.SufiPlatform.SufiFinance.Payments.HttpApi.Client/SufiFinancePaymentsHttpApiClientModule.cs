using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Http.Client;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

[DependsOn(
    typeof(SufiFinancePaymentsApplicationContractsModule),
    typeof(SufiFinanceHttpApiClientModule),
    typeof(AbpHttpClientModule))]
public class SufiFinancePaymentsHttpApiClientModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClientProxies(
            typeof(SufiFinancePaymentsApplicationContractsModule).Assembly,
            SufiFinanceConsts.RemoteServiceName);
    }
}
