using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.HelpDesk;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Services;
using Volo.Abp.Modularity;
using Volo.Abp.Domain;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing;

[DependsOn(
    typeof(HelpDeskTicketingDomainSharedModule),
    typeof(HelpDeskDomainModule),
    typeof(AbpDddDomainModule)
)]
public class HelpDeskTicketingDomainModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddTransient<ITicketNumberGenerator, TicketNumberGenerator>();
    }
}
