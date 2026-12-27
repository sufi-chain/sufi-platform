using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Localization;
using SufiChain.SufiPlatform.AspNetCore.Mvc;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat;

[DependsOn(
    typeof(HelpDeskLiveChatApplicationContractsModule),
    typeof(SufiAspNetCoreMvcModule)
)]
public class HelpDeskLiveChatHttpApiModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpContextAccessor();
        context.Services.AddScoped<LiveChatEmbeddingSiteContext>();
        context.Services.AddScoped<ILiveChatEmbeddingSite>(sp => sp.GetRequiredService<LiveChatEmbeddingSiteContext>());
        context.Services.AddScoped<CircuitHandler, LiveChatVisitorTenantCircuitHandler>();
        context.Services.AddTransient<IStartupFilter, LiveChatVisitorFrameHeaderStartupFilter>();
    }
}
