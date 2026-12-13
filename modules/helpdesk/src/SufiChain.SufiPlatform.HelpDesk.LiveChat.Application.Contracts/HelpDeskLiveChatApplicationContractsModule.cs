using SufiChain.SufiPlatform.HelpDesk;
using SufiChain.SufiPlatform.Authorization;
using SufiChain.SufiPlatform.Ddd;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat;

[DependsOn(
    typeof(HelpDeskLiveChatDomainSharedModule),
    typeof(HelpDeskApplicationContractsModule),
    typeof(SufiDddApplicationContractsModule),
    typeof(SufiAuthorizationModule)
)]
public class HelpDeskLiveChatApplicationContractsModule : AbpModule
{
}
