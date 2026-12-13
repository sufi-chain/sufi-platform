using SufiChain.SufiPlatform.Ddd;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.Branding;

[DependsOn(
    typeof(SufiBrandingDomainSharedModule),
    typeof(SufiDddApplicationContractsModule)
)]
public class SufiBrandingApplicationContractsModule : AbpModule
{
}
