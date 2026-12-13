using SufiChain.SufiPlatform.Authorization.Permissions;
using SufiChain.SufiPlatform.Dashboard.Localization;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.Dashboard.Permissions;

public class DashboardPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup(DashboardPermissions.GroupName, L("Permission:Dashboard"));

        var dashboard = group.AddPermission(DashboardPermissions.Dashboard.View, L("Permission:Dashboard_View"));
        dashboard.AddChild(DashboardPermissions.Dashboard.ViewBI, L("Permission:Dashboard_ViewBI"));
        group.AddPermission(DashboardPermissions.Settings.Manage, L("Permission:SufiDashboard.Settings"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<SufiDashboardResource>(name);
    }
}
