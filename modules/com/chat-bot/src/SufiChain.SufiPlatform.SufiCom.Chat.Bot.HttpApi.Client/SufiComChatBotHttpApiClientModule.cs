using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Http.Client;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot;

[DependsOn(
    typeof(SufiComChatBotApplicationContractsModule),
    typeof(AbpHttpClientModule)
)]
public class SufiComChatBotHttpApiClientModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClientProxies(
            typeof(SufiComChatBotApplicationContractsModule).Assembly,
            remoteServiceConfigurationName: ChatBotRemoteServiceConsts.RemoteServiceName);
    }
}
