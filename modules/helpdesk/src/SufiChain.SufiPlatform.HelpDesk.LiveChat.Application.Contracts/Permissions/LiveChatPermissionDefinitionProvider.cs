using SufiChain.SufiPlatform.HelpDesk.LiveChat.Localization;
using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.Authorization.Permissions;

using Volo.Abp.Localization;
namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Permissions;

public class LiveChatPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup(LiveChatPermissions.GroupName, L("Permission:SufiHelpDesk.LiveChat"));

        // sufi-chain#490: live chat is only reachable while the LiveChat edition feature is on.
        // Every permission in the group (parent and children) carries the feature state checker
        // because ABP evaluates a child permission on its own, not through its parent.
        var sessions = group.AddPermission(LiveChatPermissions.Sessions.Default, L("Permission:SufiHelpDesk.LiveChat.Sessions"))
            .RequireFeatures(HelpDeskFeatures.Names.LiveChat);
        sessions.AddChild(LiveChatPermissions.Sessions.View, L("Permission:SufiHelpDesk.LiveChat.Sessions.View")).RequireFeatures(HelpDeskFeatures.Names.LiveChat);
        sessions.AddChild(LiveChatPermissions.Sessions.Manage, L("Permission:SufiHelpDesk.LiveChat.Sessions.Manage")).RequireFeatures(HelpDeskFeatures.Names.LiveChat);
        sessions.AddChild(LiveChatPermissions.Sessions.Close, L("Permission:SufiHelpDesk.LiveChat.Sessions.Close")).RequireFeatures(HelpDeskFeatures.Names.LiveChat);

        var handoff = group.AddPermission(LiveChatPermissions.Handoff.Default, L("Permission:SufiHelpDesk.LiveChat.Handoff"))
            .RequireFeatures(HelpDeskFeatures.Names.LiveChat);
        handoff.AddChild(LiveChatPermissions.Handoff.TakeOver, L("Permission:SufiHelpDesk.LiveChat.Handoff.TakeOver")).RequireFeatures(HelpDeskFeatures.Names.LiveChat);
        handoff.AddChild(LiveChatPermissions.Handoff.GiveToAi, L("Permission:SufiHelpDesk.LiveChat.Handoff.GiveToAi")).RequireFeatures(HelpDeskFeatures.Names.LiveChat);
        handoff.AddChild(LiveChatPermissions.Handoff.Transfer, L("Permission:SufiHelpDesk.LiveChat.Handoff.Transfer")).RequireFeatures(HelpDeskFeatures.Names.LiveChat);

        group.AddPermission(LiveChatPermissions.ViewTranscripts, L("Permission:SufiHelpDesk.LiveChat.ViewTranscripts")).RequireFeatures(HelpDeskFeatures.Names.LiveChat);
        group.AddPermission(LiveChatPermissions.ManageInboxes, L("Permission:SufiHelpDesk.LiveChat.ManageInboxes")).RequireFeatures(HelpDeskFeatures.Names.LiveChat);
        group.AddPermission(LiveChatPermissions.ManagePresence, L("Permission:SufiHelpDesk.LiveChat.ManagePresence")).RequireFeatures(HelpDeskFeatures.Names.LiveChat);
        group.AddPermission(LiveChatPermissions.UseAi, L("Permission:SufiHelpDesk.LiveChat.UseAi")).RequireFeatures(HelpDeskFeatures.Names.LiveChat);
        group.AddPermission(LiveChatPermissions.CreateTicket, L("Permission:SufiHelpDesk.LiveChat.CreateTicket")).RequireFeatures(HelpDeskFeatures.Names.LiveChat);
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<LiveChatResource>(name);
    }
}
