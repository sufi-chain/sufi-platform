using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiWorks.Localization;
using SufiChain.SufiPlatform.Authorization.Permissions;

using Volo.Abp.Localization;
namespace SufiChain.SufiPlatform.SufiWorks.Permissions;

public class HelpDeskPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup(HelpDeskPermissions.GroupName, L("Permission:SufiWorks"));
        var tags = group.AddPermission(HelpDeskPermissions.Tags.Default, L("Permission:SufiWorks.Tags"));
        tags.AddChild(HelpDeskPermissions.Tags.Create, L("Permission:SufiWorks.Tags.Create"));
        tags.AddChild(HelpDeskPermissions.Tags.Edit, L("Permission:SufiWorks.Tags.Edit"));
        tags.AddChild(HelpDeskPermissions.Tags.Delete, L("Permission:SufiWorks.Tags.Delete"));

        var projects = group.AddPermission(HelpDeskPermissions.Projects.Default, L("Permission:SufiWorks.Projects"));
        projects.AddChild(HelpDeskPermissions.Projects.Create, L("Permission:SufiWorks.Projects.Create"));
        projects.AddChild(HelpDeskPermissions.Projects.Edit, L("Permission:SufiWorks.Projects.Edit"));
        projects.AddChild(HelpDeskPermissions.Projects.Delete, L("Permission:SufiWorks.Projects.Delete"));
        projects.AddChild(
            HelpDeskPermissions.Projects.ManageLanguages,
            L("Permission:SufiWorks.Projects.ManageLanguages"));
        projects.AddChild(
            HelpDeskPermissions.Projects.ManageAIWorkspaces,
            L("Permission:SufiWorks.Projects.ManageAIWorkspaces"));
        projects.AddChild(
            HelpDeskPermissions.Projects.ViewAll,
            L("Permission:SufiWorks.Projects.ViewAll"));

        group.AddPermission(HelpDeskPermissions.Settings.Manage, L("Permission:SufiWorks.Settings"));

        group.AddPermission(HelpDeskPermissions.Budgets.Default, L("Permission:SufiWorks.Budgets"))
            .RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(HelpDeskPermissions.Budgets.Manage, L("Permission:SufiWorks.Budgets.Manage"))
            .RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(HelpDeskPermissions.Budgets.ManageRates, L("Permission:SufiWorks.Budgets.ManageRates"))
            .RequireFeatures(HelpDeskFeatures.Names.Ticketing);
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<HelpDeskResource>(name);
    }
}
