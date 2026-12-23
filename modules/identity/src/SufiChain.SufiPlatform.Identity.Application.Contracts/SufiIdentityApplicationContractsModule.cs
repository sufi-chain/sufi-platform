using SufiChain.SufiPlatform.Authorization;
using SufiChain.SufiPlatform.Ddd;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.Identity;

[DependsOn(
    typeof(SufiDddApplicationContractsModule),
    typeof(SufiAuthorizationModule),
    typeof(SufiIdentityDomainSharedModule)
)]
public class SufiIdentityApplicationContractsModule : AbpModule
{
}
