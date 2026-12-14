using System;
using System.Threading;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.SufiCom.Inbox;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Services;

/// <summary>
/// Client-side connection to the inbox SignalR hub for live notification updates.
/// </summary>
public interface IInboxHubClientService : IAsyncDisposable
{
    /// <summary>
    /// Raised when a new notification is pushed to the current user.
    /// Provides the notification and the new unread count.
    /// </summary>
    event Func<InboxNotificationDto, long, Task>? NotificationReceived;

    /// <summary>
    /// Raised when the current user's unread count changes (e.g. mark-as-read on another tab).
    /// </summary>
    event Func<long, Task>? UnreadCountChanged;

    /// <summary>
    /// Whether the hub connection is currently established.
    /// </summary>
    bool IsConnected { get; }

    /// <summary>
    /// Tries to connect to the inbox hub. Returns false when the hub is not
    /// mapped by the host or the connection fails; callers fall back to load-on-open.
    /// </summary>
    Task<bool> TryConnectAsync(CancellationToken cancellationToken = default);
}
