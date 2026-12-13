using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Http.Client;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

[DependsOn(
    typeof(SufiFinanceWalletsApplicationContractsModule),
    typeof(SufiFinanceHttpApiClientModule),
    typeof(AbpHttpClientModule))]
public class SufiFinanceWalletsHttpApiClientModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClientProxies(
            typeof(SufiFinanceWalletsApplicationContractsModule).Assembly,
            SufiFinanceConsts.RemoteServiceName);
    }
}
