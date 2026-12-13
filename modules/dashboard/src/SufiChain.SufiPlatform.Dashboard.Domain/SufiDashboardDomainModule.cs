using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.Dashboard;

[DependsOn(
    typeof(SufiDashboardDomainSharedModule)
)]
public class SufiDashboardDomainModule : AbpModule
{
}
