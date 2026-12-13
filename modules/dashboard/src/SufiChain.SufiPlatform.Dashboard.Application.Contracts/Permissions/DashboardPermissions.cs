using Volo.Abp.Reflection;

namespace SufiChain.SufiPlatform.Dashboard.Permissions;

/// <summary>
/// Permission constants for the Dashboard module.
/// </summary>
public static class DashboardPermissions
{
    public const string GroupName = "SufiDashboard";

    public static class Dashboard
    {
        /// <summary>View the main panel dashboard and per-module stat tiles.</summary>
        public const string View = GroupName + ".Dashboard.View";

        /// <summary>View the BI Hooshvare stats catalog endpoint.</summary>
        public const string ViewBI = GroupName + ".Dashboard.ViewBI";
    }

    public static class Settings
    {
        public const string Manage = GroupName + ".Settings";
    }

    public static string[] GetAll()
    {
        return ReflectionHelper.GetPublicConstantsRecursively(typeof(DashboardPermissions));
    }
}
