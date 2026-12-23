using Volo.Abp.Domain;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCom.Chat;

[DependsOn(
    typeof(AbpDddDomainModule),
    typeof(AbpDistributedLockingAbstractionsModule),
    typeof(SufiComChatDomainSharedModule)
)]
public class SufiComChatDomainModule : AbpModule
{
}
