using Volo.Abp.Domain;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCom.Chat;

[DependsOn(
    typeof(AbpDddDomainModule),
    typeof(SufiComChatDomainSharedModule)
)]
public class SufiComChatDomainModule : AbpModule
{
}
