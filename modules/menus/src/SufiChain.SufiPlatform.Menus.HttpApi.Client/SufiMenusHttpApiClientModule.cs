using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Http.Client;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.Menus;

[DependsOn(typeof(SufiMenusApplicationContractsModule), typeof(AbpHttpClientModule))]
public class SufiMenusHttpApiClientModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClientProxies(
            typeof(SufiMenusApplicationContractsModule).Assembly,
            MenusConsts.ModuleName);
    }
}
