using SufiChain.SufiPlatform.SufiCom.Localization;
using Volo.Abp.Modularity;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.Permissions;
using SufiChain.SufiPlatform.TextTemplating;
using Volo.Abp.Domain;

using Volo.Abp.MultiTenancy;
namespace SufiChain.SufiPlatform.SufiCom;

[DependsOn(
    typeof(SufiComDomainSharedModule),
    typeof(AbpDddDomainModule),
    typeof(SufiTextTemplatingModule),
    typeof(AbpMultiTenancyModule),
    typeof(SufiPermissionsDomainModule),
    typeof(SufiComModule),
    typeof(SufiChain.SufiPlatform.EventBus.SufiEventBusAbstractionsModule)
)]
public class SufiComDomainModule : AbpModule
{
}
