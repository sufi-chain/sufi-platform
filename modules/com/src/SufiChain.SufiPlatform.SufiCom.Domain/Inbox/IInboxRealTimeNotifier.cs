using System;
using System.Threading.Tasks;

namespace SufiChain.SufiPlatform.SufiCom.Inbox;

/// <summary>
/// Abstraction for pushing inbox notifications to connected clients in real time.
/// The default implementation is a no-op; the SignalR hub layer replaces it.
/// </summary>
public interface IInboxRealTimeNotifier
{
    /// <summary>
    /// Notifies a user about a newly received inbox notification.
    /// </summary>
    Task NotifyAsync(InboxNotification notification, long unreadCount);

    /// <summary>
    /// Notifies a user that their unread count changed (e.g. after mark-as-read).
    /// </summary>
    Task NotifyUnreadCountAsync(Guid userId, long unreadCount);
}
