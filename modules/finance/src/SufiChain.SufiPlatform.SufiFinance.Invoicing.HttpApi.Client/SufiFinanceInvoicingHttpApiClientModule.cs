using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Http.Client;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;

[DependsOn(
    typeof(SufiFinanceInvoicingApplicationContractsModule),
    typeof(SufiFinanceHttpApiClientModule),
    typeof(AbpHttpClientModule))]
public class SufiFinanceInvoicingHttpApiClientModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClientProxies(
            typeof(SufiFinanceInvoicingApplicationContractsModule).Assembly,
            SufiFinanceConsts.RemoteServiceName);
    }
}
