using SufiChain.SufiPlatform.Ddd;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCRM;

[DependsOn(
    typeof(SufiDddApplicationModule),
    typeof(SufiCRMDomainModule),
    typeof(SufiCRMApplicationContractsModule))]
public class SufiCRMApplicationModule : AbpModule
{
}
