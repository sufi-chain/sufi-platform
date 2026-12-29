using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;

public class AIHooshvarePermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup(
            AIHooshvarePermissions.GroupName,
            L("Permission:AIHooshvare"));

        var hooshvares = group.AddPermission(
            AIHooshvarePermissions.Default,
            L("Permission:AIHooshvare"));

        hooshvares.AddChild(AIHooshvarePermissions.Create, L("Permission:AIHooshvare.Create"));
        hooshvares.AddChild(AIHooshvarePermissions.Edit, L("Permission:AIHooshvare.Edit"));
        hooshvares.AddChild(AIHooshvarePermissions.Delete, L("Permission:AIHooshvare.Delete"));
        hooshvares.AddChild(AIHooshvarePermissions.ManagePrompts, L("Permission:AIHooshvare.ManagePrompts"));
        hooshvares.AddChild(AIHooshvarePermissions.Use, L("Permission:AIHooshvare.Use"));
        hooshvares.AddChild(AIHooshvarePermissions.Agents, L("Permission:AIHooshvare.Agents"));
        hooshvares.AddChild(AIHooshvarePermissions.ViewRuns, L("Permission:AIHooshvare.ViewRuns"));
        hooshvares.AddChild(
            AIHooshvarePermissions.ViewRawProviderDiagnostics,
            L("Permission:AIHooshvare.ViewRawProviderDiagnostics"));
        hooshvares.AddChild(
            AIHooshvarePermissions.Settings,
            L("Permission:AIHooshvare.Settings"),
            multiTenancySide: MultiTenancySides.Host);
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<AIHooshvareResource>(name);
    }
}
