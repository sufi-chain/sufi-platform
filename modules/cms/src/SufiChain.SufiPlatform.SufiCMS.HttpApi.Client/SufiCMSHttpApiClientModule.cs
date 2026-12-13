using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Http.Client;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCMS;

[DependsOn(
    typeof(SufiCMSApplicationContractsModule),
    typeof(AbpHttpClientModule))]
public class SufiCMSHttpApiClientModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClientProxies(
            typeof(SufiCMSApplicationContractsModule).Assembly,
            CMSConsts.ModuleName);
    }
}
