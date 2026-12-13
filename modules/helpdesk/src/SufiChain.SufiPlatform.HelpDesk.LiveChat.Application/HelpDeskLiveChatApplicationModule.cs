using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SufiChain.SufiPlatform.HelpDesk;
using SufiChain.SufiPlatform.SufiAI.Hooshvare;
using SufiChain.SufiPlatform.Authorization;
using SufiChain.SufiPlatform.Ddd;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Workers;
using Volo.Abp;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat;

[DependsOn(
    typeof(HelpDeskLiveChatDomainModule),
    typeof(HelpDeskLiveChatApplicationContractsModule),
    typeof(HelpDeskApplicationModule),
    typeof(SufiDddApplicationModule),
    typeof(SufiAuthorizationModule),
    typeof(SufiAIHooshvareApplicationModule),
    typeof(AbpBackgroundWorkersModule),
    typeof(SufiChain.SufiPlatform.EventBus.SufiEventBusAbstractionsModule)
)]
public class HelpDeskLiveChatApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Replace(ServiceDescriptor.Transient<Inboxes.ILiveChatInboxResolver, Inboxes.LiveChatInboxResolver>());
        context.Services.Replace(ServiceDescriptor.Transient<Services.ILiveChatHandoffService, Services.LiveChatHandoffApplicationService>());
    }

    public override async Task OnApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        // Idle-session sweep runs only when the host enables background workers.
        await context.AddBackgroundWorkerAsync<LiveChatSessionSweepWorker>();
    }
}
