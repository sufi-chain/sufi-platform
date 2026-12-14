using Volo.Abp.Application;
using Volo.Abp.Authorization;
using Volo.Abp.Modularity;
using SufiChain.SufiPlatform.SufiCom;

namespace SufiChain.SufiPlatform.SufiCom.Chat;

[DependsOn(
    typeof(SufiComForeignHostContractsModule),
    typeof(SufiComChatDomainSharedModule),
    typeof(AbpDddApplicationContractsModule),
    typeof(AbpAuthorizationModule)
)]
public class SufiComChatApplicationContractsModule : AbpModule
{
}
