using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Http.Client;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiFinance;

[DependsOn(typeof(SufiFinanceApplicationContractsModule), typeof(AbpHttpClientModule))]
public class SufiFinanceHttpApiClientModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClientProxies(
            typeof(SufiFinanceApplicationContractsModule).Assembly,
            SufiFinanceConsts.RemoteServiceName);
    }
}
