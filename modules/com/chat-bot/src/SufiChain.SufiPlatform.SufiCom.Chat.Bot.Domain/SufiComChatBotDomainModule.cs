using Volo.Abp.Domain;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot;

[DependsOn(
    typeof(AbpDddDomainModule),
    typeof(SufiComChatBotDomainSharedModule)
)]
public class SufiComChatBotDomainModule : AbpModule
{
}
