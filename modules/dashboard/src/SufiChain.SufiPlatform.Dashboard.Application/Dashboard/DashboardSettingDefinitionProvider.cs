using SufiChain.SufiPlatform.Dashboard.Localization;
using Volo.Abp.Localization;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.Dashboard.Dashboard;

/// <summary>
/// Dashboard settings. Currently exposes the distributed-cache TTL for aggregated stats.
/// </summary>
public class DashboardSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        context.Add(
            new SettingDefinition(
                DashboardSettings.CacheMinutes,
                defaultValue: "5",
                displayName: L("Setting:SufiDashboard.CacheMinutes"),
                description: L("Setting:SufiDashboard.CacheMinutes.Description"),
                isVisibleToClients: false,
                isInherited: true),

            new SettingDefinition(
                DashboardSettings.Shortcuts,
                defaultValue: string.Empty,
                displayName: L("Dashboard:Widgets"),
                description: L("Dashboard:Widgets:Hint"),
                isVisibleToClients: true,
                isInherited: false)
        );
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<SufiDashboardResource>(name);
    }
}

public static class DashboardSettings
{
    public const string CacheMinutes = "SufiDashboard.CacheMinutes";
    public const string Shortcuts = "SufiDashboard.Shortcuts";
}
