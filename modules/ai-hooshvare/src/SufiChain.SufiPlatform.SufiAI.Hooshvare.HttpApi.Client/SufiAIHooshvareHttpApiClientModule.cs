using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Http.Client;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare;

[DependsOn(
    typeof(SufiAIHooshvareApplicationContractsModule),
    typeof(AbpHttpClientModule))]
public class SufiAIHooshvareHttpApiClientModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClientProxies(
            typeof(SufiAIHooshvareApplicationContractsModule).Assembly);
    }
}
