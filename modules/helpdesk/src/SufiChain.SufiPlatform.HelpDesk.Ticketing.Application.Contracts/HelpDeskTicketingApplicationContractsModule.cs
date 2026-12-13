using SufiChain.SufiPlatform.HelpDesk;
using SufiChain.SufiPlatform.Authorization;
using SufiChain.SufiPlatform.Ddd;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing;

[DependsOn(
    typeof(HelpDeskTicketingDomainSharedModule),
    typeof(HelpDeskApplicationContractsModule),
    typeof(SufiDddApplicationContractsModule),
    typeof(SufiAuthorizationModule)
)]
public class HelpDeskTicketingApplicationContractsModule : AbpModule
{
}
