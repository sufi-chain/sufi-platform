using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;

using Volo.Abp.Http.Client;
namespace SufiChain.SufiPlatform.SufiCom.Chat;

[DependsOn(
    typeof(SufiComChatApplicationContractsModule),
    typeof(AbpHttpClientModule)
)]
public class SufiComChatHttpApiClientModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClientProxies(
            typeof(SufiComChatApplicationContractsModule).Assembly,
            remoteServiceConfigurationName: ChatRemoteServiceConsts.RemoteServiceName
        );
    }
}
