using SufiChain.SufiPlatform.HelpDesk.Ticketing.Localization;
using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.Authorization.Permissions;

using Volo.Abp.Localization;
namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;

public class TicketingPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup(TicketingPermissions.GroupName, L("Permission:SufiHelpDesk.Ticketing"));

        // sufi-chain#490: ticketing is only reachable while the Ticketing edition feature is on.
        // Every permission in the group (parent and children) carries the feature state checker
        // because ABP evaluates a child permission on its own, not through its parent.
        var tickets = group.AddPermission(TicketingPermissions.Tickets.Default, L("Permission:SufiHelpDesk.Ticketing.Tickets"))
            .RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        tickets.AddChild(TicketingPermissions.Tickets.Create, L("Permission:SufiHelpDesk.Ticketing.Tickets.Create")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        tickets.AddChild(TicketingPermissions.Tickets.Update, L("Permission:SufiHelpDesk.Ticketing.Tickets.Update")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        tickets.AddChild(TicketingPermissions.Tickets.Delete, L("Permission:SufiHelpDesk.Ticketing.Tickets.Delete")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        tickets.AddChild(TicketingPermissions.Tickets.My, L("Permission:SufiHelpDesk.Ticketing.Tickets.My")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);

        var comments = group.AddPermission(TicketingPermissions.Comments.Default, L("Permission:SufiHelpDesk.Ticketing.Comments"))
            .RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        comments.AddChild(TicketingPermissions.Comments.Create, L("Permission:SufiHelpDesk.Ticketing.Comments.Create")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        comments.AddChild(TicketingPermissions.Comments.ManageAttachments, L("Permission:SufiHelpDesk.Ticketing.Comments.ManageAttachments")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);

        group.AddPermission(TicketingPermissions.Assign, L("Permission:SufiHelpDesk.Ticketing.Assign")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.ManageAgentPresence, L("Permission:SufiHelpDesk.Ticketing.ManageAgentPresence")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.Escalate, L("Permission:SufiHelpDesk.Ticketing.Escalate")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.ManageSla, L("Permission:SufiHelpDesk.Ticketing.ManageSla")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.ManageRouting, L("Permission:SufiHelpDesk.Ticketing.ManageRouting")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.UseAiSuggestions, L("Permission:SufiHelpDesk.Ticketing.UseAiSuggestions")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.ManageNotifications, L("Permission:SufiHelpDesk.Ticketing.ManageNotifications")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.ViewReports, L("Permission:SufiHelpDesk.Ticketing.ViewReports")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.ManageCannedResponses, L("Permission:SufiHelpDesk.Ticketing.ManageCannedResponses")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.ManageWorkflows, L("Permission:SufiHelpDesk.Ticketing.ManageWorkflows")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.ManageBoards, L("Permission:SufiHelpDesk.Ticketing.ManageBoards")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.ManageAutomation, L("Permission:SufiHelpDesk.Ticketing.ManageAutomation")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.ManageIssueTypes, L("Permission:SufiHelpDesk.Ticketing.ManageIssueTypes")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.ManageSprints, L("Permission:SufiHelpDesk.Ticketing.ManageSprints")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.ShareSavedFilters, L("Permission:SufiHelpDesk.Ticketing.ShareSavedFilters")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.LogWork, L("Permission:SufiHelpDesk.Ticketing.LogWork")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
        group.AddPermission(TicketingPermissions.ManageVersions, L("Permission:SufiHelpDesk.Ticketing.ManageVersions")).RequireFeatures(HelpDeskFeatures.Names.Ticketing);
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<TicketingResource>(name);
    }
}
