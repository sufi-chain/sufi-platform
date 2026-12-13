using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.Dashboard.Dashboard;
using SufiChain.SufiPlatform.Dashboard.Providers;
using SufiChain.SufiPlatform.Ddd;
using Volo.Abp.Caching;
using Volo.Abp.Modularity;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.Dashboard;

[DependsOn(
    typeof(SufiDashboardDomainModule),
    typeof(SufiDashboardApplicationContractsModule),
    typeof(SufiDddApplicationModule),
    typeof(AbpCachingModule),
    typeof(AbpSettingsModule)
)]
public class SufiDashboardApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        // A provider is skipped when the host did not register its application service.
        DashboardModuleStatsRegistration.AddProviders(context.Services);
    }
}
