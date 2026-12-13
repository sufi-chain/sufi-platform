using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Http.Client;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCRM;

[DependsOn(
    typeof(SufiCRMApplicationContractsModule),
    typeof(AbpHttpClientModule)
)]
public class SufiCRMHttpApiClientModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClientProxies(
            typeof(SufiCRMApplicationContractsModule).Assembly,
            remoteServiceConfigurationName: SufiCRMRemoteServiceConsts.RemoteServiceName);
    }
}
