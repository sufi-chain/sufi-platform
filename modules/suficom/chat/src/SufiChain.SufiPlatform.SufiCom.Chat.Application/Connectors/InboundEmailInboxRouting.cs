using SufiChain.SufiPlatform.SufiCom.BusinessChannels;
using SufiChain.SufiPlatform.SufiCom.Channels;
using SufiChain.SufiPlatform.SufiCom.Notifications;

namespace SufiChain.SufiPlatform.SufiCom.Channels;

/// <summary>
/// After an inbound email is saved: which channel to stamp, whether the operator inbox shows it,
/// and the operator notification. More than one Email mailbox stays unrouted.
/// </summary>
public static class InboundEmailInboxRouting
{
    public static bool IsEmail(string? connectorName) =>
        string.Equals(connectorName, ChannelNames.Email, StringComparison.Ordinal);

    public static ChannelAccountBinding? ChooseMailbox(IReadOnlyList<ChannelAccountBinding> enabled)
    {
        return enabled.Count == 1 ? enabled[0] : null;
    }

    public static bool IncludeUnroutedEmail(ConversationKind kind, Guid? channelId) =>
        kind == ConversationKind.Email && (channelId == null || channelId == Guid.Empty);

    public static InboxNotificationEto CreateNotification(
        Guid sessionId,
        string? title,
        string? from,
        IReadOnlyList<Guid> operatorUserIds)
    {
        return new InboxNotificationEto
        {
            NotificationId = sessionId,
            Title = string.IsNullOrWhiteSpace(title) ? "Email" : title,
            Body = from,
            UserIds = operatorUserIds.Distinct().ToList(),
            Category = "chat-email",
            Source = "chat-email-inbound",
            Url = "/panel/admin/communications/chat/sessions/" + sessionId.ToString("D"),
            Data = new Dictionary<string, string>
            {
                ["sessionId"] = sessionId.ToString("D")
            }
        };
    }

    public static bool IsInboxLockFailure(Exception exception) =>
        exception.ToString().Contains("AbpInbox_Default", StringComparison.Ordinal);
}
