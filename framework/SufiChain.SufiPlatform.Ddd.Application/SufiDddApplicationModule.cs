using SufiChain.SufiPlatform.Core;
using Volo.Abp.Application;
using Volo.Abp.Domain;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.Ddd;

[DependsOn(
    typeof(AbpDddApplicationModule),
    typeof(AbpDddDomainModule),
    typeof(SufiModule),
    typeof(SufiDddApplicationContractsModule)
)]
public class SufiDddApplicationModule : AbpModule
{
}
