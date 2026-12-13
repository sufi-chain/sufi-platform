using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.HelpDesk.Localization;
using SufiChain.SufiPlatform.Authorization.Permissions;

using Volo.Abp.Localization;
namespace SufiChain.SufiPlatform.HelpDesk.Permissions;

public class HelpDeskPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup(HelpDeskPermissions.GroupName, L("Permission:SufiHelpDesk"));
        var tags = group.AddPermission(HelpDeskPermissions.Tags.Default, L("Permission:SufiHelpDesk.Tags"));
        tags.AddChild(HelpDeskPermissions.Tags.Create, L("Permission:SufiHelpDesk.Tags.Create"));
        tags.AddChild(HelpDeskPermissions.Tags.Edit, L("Permission:SufiHelpDesk.Tags.Edit"));
        tags.AddChild(HelpDeskPermissions.Tags.Delete, L("Permission:SufiHelpDesk.Tags.Delete"));

        var projects = group.AddPermission(HelpDeskPermissions.Projects.Default, L("Permission:SufiHelpDesk.Projects"));
        projects.AddChild(HelpDeskPermissions.Projects.Create, L("Permission:SufiHelpDesk.Projects.Create"));
        projects.AddChild(HelpDeskPermissions.Projects.Edit, L("Permission:SufiHelpDesk.Projects.Edit"));
        projects.AddChild(HelpDeskPermissions.Projects.Delete, L("Permission:SufiHelpDesk.Projects.Delete"));
        projects.AddChild(
            HelpDeskPermissions.Projects.ManageLanguages,
            L("Permission:SufiHelpDesk.Projects.ManageLanguages"));
        projects.AddChild(
            HelpDeskPermissions.Projects.ManageAIWorkspaces,
            L("Permission:SufiHelpDesk.Projects.ManageAIWorkspaces"));
        projects.AddChild(
            HelpDeskPermissions.Projects.ViewAll,
            L("Permission:SufiHelpDesk.Projects.ViewAll"));

        group.AddPermission(HelpDeskPermissions.Settings.Manage, L("Permission:SufiHelpDesk.Settings"));

        group.AddPermission(HelpDeskPermissions.Budgets.Default, L("Permission:SufiHelpDesk.Budgets"))
            .RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(HelpDeskPermissions.Budgets.Manage, L("Permission:SufiHelpDesk.Budgets.Manage"))
            .RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(HelpDeskPermissions.Budgets.ManageRates, L("Permission:SufiHelpDesk.Budgets.ManageRates"))
            .RequireFeatures(HelpDeskFeatures.Names.Ticketing);
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<HelpDeskResource>(name);
    }
}
