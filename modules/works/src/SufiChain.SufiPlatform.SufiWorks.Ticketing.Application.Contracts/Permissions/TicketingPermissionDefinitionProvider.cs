using SufiChain.SufiPlatform.SufiWorks.Ticketing.Localization;
using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.Authorization.Permissions;

using Volo.Abp.Localization;
namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;

public class TicketingPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup(TicketingPermissions.GroupName, L("Permission:SufiWorks.Ticketing"));

        // sufi-chain#490: ticketing is only reachable while the Ticketing edition feature is on.
        // Every permission in the group (parent and children) carries the feature state checker
        // because ABP evaluates a child permission on its own, not through its parent.
        var tickets = group.AddPermission(TicketingPermissions.Tickets.Default, L("Permission:SufiWorks.Ticketing.Tickets"))
            .RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        tickets.AddChild(TicketingPermissions.Tickets.Create, L("Permission:SufiWorks.Ticketing.Tickets.Create")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        tickets.AddChild(TicketingPermissions.Tickets.Update, L("Permission:SufiWorks.Ticketing.Tickets.Update")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        tickets.AddChild(TicketingPermissions.Tickets.Delete, L("Permission:SufiWorks.Ticketing.Tickets.Delete")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        tickets.AddChild(TicketingPermissions.Tickets.My, L("Permission:SufiWorks.Ticketing.Tickets.My")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);

        var comments = group.AddPermission(TicketingPermissions.Comments.Default, L("Permission:SufiWorks.Ticketing.Comments"))
            .RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        comments.AddChild(TicketingPermissions.Comments.Create, L("Permission:SufiWorks.Ticketing.Comments.Create")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        comments.AddChild(TicketingPermissions.Comments.ManageAttachments, L("Permission:SufiWorks.Ticketing.Comments.ManageAttachments")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);

        group.AddPermission(TicketingPermissions.Assign, L("Permission:SufiWorks.Ticketing.Assign")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.ManageAgentPresence, L("Permission:SufiWorks.Ticketing.ManageAgentPresence")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.Escalate, L("Permission:SufiWorks.Ticketing.Escalate")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.ManageSla, L("Permission:SufiWorks.Ticketing.ManageSla")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.ManageRouting, L("Permission:SufiWorks.Ticketing.ManageRouting")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.UseAiSuggestions, L("Permission:SufiWorks.Ticketing.UseAiSuggestions")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.ManageNotifications, L("Permission:SufiWorks.Ticketing.ManageNotifications")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.ViewReports, L("Permission:SufiWorks.Ticketing.ViewReports")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.ManageCannedResponses, L("Permission:SufiWorks.Ticketing.ManageCannedResponses")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.ManageWorkflows, L("Permission:SufiWorks.Ticketing.ManageWorkflows")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.ManageBoards, L("Permission:SufiWorks.Ticketing.ManageBoards")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.ManageAutomation, L("Permission:SufiWorks.Ticketing.ManageAutomation")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.ManageIssueTypes, L("Permission:SufiWorks.Ticketing.ManageIssueTypes")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.ManageSprints, L("Permission:SufiWorks.Ticketing.ManageSprints")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.ShareSavedFilters, L("Permission:SufiWorks.Ticketing.ShareSavedFilters")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.LogWork, L("Permission:SufiWorks.Ticketing.LogWork")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.ManageVersions, L("Permission:SufiWorks.Ticketing.ManageVersions")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<TicketingResource>(name);
    }
}
