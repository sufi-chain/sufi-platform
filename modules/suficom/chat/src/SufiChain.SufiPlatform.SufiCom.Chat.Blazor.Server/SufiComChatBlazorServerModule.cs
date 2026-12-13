using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Server.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Server;

[DependsOn(typeof(SufiComChatBlazorModule))]
public class SufiComChatBlazorServerModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        // RemoveAll (not Replace): conventional ITransientDependency registration of the
        // null provider can leave a second descriptor that outranks a single Replace().
        context.Services.RemoveAll<IChatHubConnectionAccessTokenProvider>();
        context.Services.AddScoped<IChatHubConnectionAccessTokenProvider, ServerChatHubConnectionAccessTokenProvider>();

        // Validate/mint hub tickets so the server-side loopback connection conveys the authenticated user.
        context.Services.RemoveAll<IChatHubTicketProtector>();
        context.Services.AddSingleton<IChatHubTicketProtector, DataProtectionChatHubTicketProtector>();
    }
}
