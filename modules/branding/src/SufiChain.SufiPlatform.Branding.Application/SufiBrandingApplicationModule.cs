using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.Branding;

[DependsOn(
    typeof(SufiBrandingDomainModule),
    typeof(SufiBrandingApplicationContractsModule)
)]
public class SufiBrandingApplicationModule : AbpModule
{
}
