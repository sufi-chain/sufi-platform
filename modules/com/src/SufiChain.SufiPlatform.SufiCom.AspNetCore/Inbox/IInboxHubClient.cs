using System.Threading.Tasks;

namespace SufiChain.SufiPlatform.SufiCom.Inbox;

/// <summary>
/// Strongly-typed client contract for the inbox SignalR hub.
/// </summary>
public interface IInboxHubClient
{
    /// <summary>
    /// Pushed when a new notification arrives for the connected user.
    /// </summary>
    Task NotificationReceived(InboxNotificationDto notification, long unreadCount);

    /// <summary>
    /// Pushed when the user's unread count changes (e.g. after mark-as-read).
    /// </summary>
    Task UnreadCountChanged(long unreadCount);
}
