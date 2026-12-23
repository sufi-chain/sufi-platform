using SufiChain.SufiPlatform.Ddd;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.Features;

[DependsOn(
    typeof(SufiDddApplicationContractsModule),
    typeof(SufiFeaturesDomainSharedModule)
)]
public class SufiFeaturesApplicationContractsModule : AbpModule
{
}
