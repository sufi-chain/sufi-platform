using SufiChain.SufiPlatform.HelpDesk;
using Volo.Abp.Modularity;
using Volo.Abp.Domain;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat;

[DependsOn(
    typeof(HelpDeskLiveChatDomainSharedModule),
    typeof(HelpDeskDomainModule),
    typeof(AbpDddDomainModule)
)]
public class HelpDeskLiveChatDomainModule : AbpModule
{
}
