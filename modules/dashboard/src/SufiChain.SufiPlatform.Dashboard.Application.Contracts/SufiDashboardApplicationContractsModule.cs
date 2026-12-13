using SufiChain.SufiPlatform.Authorization;
using SufiChain.SufiPlatform.Ddd;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.Dashboard;

[DependsOn(
    typeof(SufiDashboardDomainSharedModule),
    typeof(SufiDddApplicationContractsModule),
    typeof(SufiAuthorizationModule))]
public class SufiDashboardApplicationContractsModule : AbpModule
{
}
