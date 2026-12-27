using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SufiChain.SufiPlatform.AspNetCore.Mvc;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Realtime;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.SignalR;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing;

[DependsOn(
    typeof(HelpDeskTicketingApplicationContractsModule),
    typeof(SufiAspNetCoreMvcModule),
    typeof(AbpAspNetCoreSignalRModule)
)]
public class HelpDeskTicketingHttpApiModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        // Expose all Ticketing application services as conventional (auto) API controllers.
        // Routes follow ABP conventional routing (api/services/ticketing/...). Authorization
        // is delegated to the app services' [Authorize] attributes.
        Configure<AbpAspNetCoreMvcOptions>(options =>
        {
            options.ConventionalControllers.Create(typeof(HelpDeskTicketingApplicationContractsModule).Assembly);
        });

        context.Services
            .AddSignalR()
            .AddHubOptions<TicketingHub>(options =>
            {
                options.AddFilter<TicketingHubCurrentPrincipalFilter>();
            });
    }

    public override void PostConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Replace(ServiceDescriptor.Transient<ITicketingRealtimePublisher, SignalRTicketingRealtimePublisher>());
    }
}
