namespace SufiChain.SufiPlatform.Dashboard.Dashboard;

public static class DashboardStatsVisibility
{
    public const string ShowStatsSetting = "SufiDashboard.ShowStats";

    /// <summary>Default on so Production and stage can show stats. Off only when the setting is false.</summary>
    public static bool IsEnabled(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return true;
        }

        if (string.Equals(raw, "false", StringComparison.OrdinalIgnoreCase) || raw == "0")
        {
            return false;
        }

        return true;
    }
}
