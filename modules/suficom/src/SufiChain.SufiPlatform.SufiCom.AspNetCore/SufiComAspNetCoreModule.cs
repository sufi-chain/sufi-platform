using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SufiChain.SufiPlatform.SufiCom.Inbox;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCom;

/// <summary>
/// ASP.NET Core integration for the Communication module.
/// Registers SignalR and the inbox hub real-time notifier.
/// Hosts must map the hub endpoint: <c>endpoints.MapHub&lt;Inbox.InboxHub&gt;(Inbox.InboxHub.HubUrl);</c>
/// </summary>
[DependsOn(
    typeof(SufiComDomainModule),
    typeof(SufiComApplicationContractsModule)
)]
public class SufiComAspNetCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSignalR();
        context.Services.TryAddSingleton<IInboxHubTicketProtector, NullInboxHubTicketProtector>();
        context.Services.AddSingleton<IAuthorizationHandler, InboxHubAuthorizationHandler>();
        context.Services.AddAuthorization(options =>
        {
            options.AddPolicy(
                InboxNotificationConsts.HubAuthorizationPolicy,
                policy => policy.AddRequirements(new InboxHubAuthorizationRequirement()));
        });
    }
}
