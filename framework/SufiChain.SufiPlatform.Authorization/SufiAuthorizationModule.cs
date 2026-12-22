using Volo.Abp.Authorization;
using Volo.Abp.Features;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.Authorization;

[DependsOn(
    typeof(AbpAuthorizationModule),
    typeof(AbpFeaturesModule)
)]
public class SufiAuthorizationModule : AbpModule
{
}
