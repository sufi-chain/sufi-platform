using SufiChain.SufiPlatform.SufiWorks;
using Volo.Abp.Modularity;
using Volo.Abp.Domain;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat;

[DependsOn(
    typeof(HelpDeskLiveChatDomainSharedModule),
    typeof(HelpDeskDomainModule),
    typeof(AbpDddDomainModule)
)]
public class HelpDeskLiveChatDomainModule : AbpModule
{
}
