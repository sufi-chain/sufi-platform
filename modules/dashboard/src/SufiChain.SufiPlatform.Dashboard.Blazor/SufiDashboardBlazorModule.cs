using SufiChain.SufiPlatform.Dashboard;
using SufiChain.SufiPlatform.Dashboard.Blazor.Settings;
using SufiChain.SufiPlatform.Settings.Blazor;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.UI.Bundling;
using SufiChain.SufiPlatform.UI.Routing;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.Dashboard.Blazor;

/// <summary>
/// Makes the dashboard Razor pages routable and contributes the dashboard stylesheet.
/// Dashboard entry is via the dual-sidebar icon-rail logo (not a top-level menu item).
/// </summary>
[DependsOn(
    typeof(SufiDashboardApplicationContractsModule),
    typeof(SufiSettingsBlazorModule)
)]
public class SufiDashboardBlazorModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<SufiRouterOptions>(options =>
        {
            options.AdditionalAssemblies.Add(typeof(SufiDashboardBlazorModule).Assembly);
        });

        Configure<SettingsComponentOptions>(options =>
        {
            options.Contributors.Add(new DashboardSettingsGroupContributor());
        });

        Configure<BundleOptions>(options =>
        {
            options.StyleBundles.Add(
                SufiDashboardBundles.Styles.Global,
                "/_content/SufiChain.SufiPlatform.Dashboard.Blazor/sufi-dashboard.css");
        });
    }
}

/// <summary>Bundle name constants for the dashboard module.</summary>
public static class SufiDashboardBundles
{
    public static class Styles
    {
        public const string Global = "Blazor.SufiTheme.SufiBlazor.Global";
    }
}
