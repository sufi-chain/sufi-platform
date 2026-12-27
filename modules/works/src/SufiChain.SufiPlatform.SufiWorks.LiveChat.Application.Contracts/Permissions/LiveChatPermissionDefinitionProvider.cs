using SufiChain.SufiPlatform.SufiWorks.LiveChat.Localization;
using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.Authorization.Permissions;

using Volo.Abp.Localization;
namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Permissions;

public class LiveChatPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup(LiveChatPermissions.GroupName, L("Permission:SufiWorks.LiveChat"));

        // sufi-chain#490: live chat is only reachable while the LiveChat edition feature is on.
        // Every permission in the group (parent and children) carries the feature state checker
        // because ABP evaluates a child permission on its own, not through its parent.
        var sessions = group.AddPermission(LiveChatPermissions.Sessions.Default, L("Permission:SufiWorks.LiveChat.Sessions"))
            .RequireFeatures(HelpDeskFeatures.Names.LiveChat);
        sessions.AddChild(LiveChatPermissions.Sessions.View, L("Permission:SufiWorks.LiveChat.Sessions.View")).RequireFeatures(HelpDeskFeatures.Names.LiveChat);
        sessions.AddChild(LiveChatPermissions.Sessions.Manage, L("Permission:SufiWorks.LiveChat.Sessions.Manage")).RequireFeatures(HelpDeskFeatures.Names.LiveChat);
        sessions.AddChild(LiveChatPermissions.Sessions.Close, L("Permission:SufiWorks.LiveChat.Sessions.Close")).RequireFeatures(HelpDeskFeatures.Names.LiveChat);

        var handoff = group.AddPermission(LiveChatPermissions.Handoff.Default, L("Permission:SufiWorks.LiveChat.Handoff"))
            .RequireFeatures(HelpDeskFeatures.Names.LiveChat);
        handoff.AddChild(LiveChatPermissions.Handoff.TakeOver, L("Permission:SufiWorks.LiveChat.Handoff.TakeOver")).RequireFeatures(HelpDeskFeatures.Names.LiveChat);
        handoff.AddChild(LiveChatPermissions.Handoff.GiveToAi, L("Permission:SufiWorks.LiveChat.Handoff.GiveToAi")).RequireFeatures(HelpDeskFeatures.Names.LiveChat);
        handoff.AddChild(LiveChatPermissions.Handoff.Transfer, L("Permission:SufiWorks.LiveChat.Handoff.Transfer")).RequireFeatures(HelpDeskFeatures.Names.LiveChat);

        group.AddPermission(LiveChatPermissions.ViewTranscripts, L("Permission:SufiWorks.LiveChat.ViewTranscripts")).RequireFeatures(HelpDeskFeatures.Names.LiveChat);
        group.AddPermission(LiveChatPermissions.ManageInboxes, L("Permission:SufiWorks.LiveChat.ManageInboxes")).RequireFeatures(HelpDeskFeatures.Names.LiveChat);
        group.AddPermission(LiveChatPermissions.ManagePresence, L("Permission:SufiWorks.LiveChat.ManagePresence")).RequireFeatures(HelpDeskFeatures.Names.LiveChat);
        group.AddPermission(LiveChatPermissions.UseAi, L("Permission:SufiWorks.LiveChat.UseAi")).RequireFeatures(HelpDeskFeatures.Names.LiveChat);
        group.AddPermission(LiveChatPermissions.CreateTicket, L("Permission:SufiWorks.LiveChat.CreateTicket")).RequireFeatures(HelpDeskFeatures.Names.LiveChat);
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<LiveChatResource>(name);
    }
}
