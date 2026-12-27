using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.Core;
using Volo.Abp.Modularity;

using Volo.Abp.Http.Client;
namespace SufiChain.SufiPlatform.SufiWorks.LiveChat;

/// <summary>
/// Registers dynamic HTTP client proxies for all LiveChat application services in the
/// Application.Contracts assembly. Proxies use the <see cref="LiveChatConsts.ModuleName"/>
/// remote service name. (Equivalent to <c>sufi generate-proxy</c> but conventional.)
/// </summary>
[DependsOn(
    typeof(HelpDeskLiveChatApplicationContractsModule),
    typeof(AbpHttpClientModule)
)]
public class HelpDeskLiveChatHttpApiClientModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClientProxies(
            typeof(HelpDeskLiveChatApplicationContractsModule).Assembly,
            LiveChatConsts.ModuleName);
    }
}
