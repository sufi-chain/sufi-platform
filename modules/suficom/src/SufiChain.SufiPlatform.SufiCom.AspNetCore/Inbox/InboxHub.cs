using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace SufiChain.SufiPlatform.SufiCom.Inbox;

/// <summary>
/// SignalR hub for real-time inbox notifications.
/// Server-to-client push only; the server addresses users via Clients.User(userId).
/// Hosts map this hub, e.g.: <c>endpoints.MapHub&lt;InboxHub&gt;(InboxHub.HubUrl);</c>
/// </summary>
[Authorize(Policy = InboxNotificationConsts.HubAuthorizationPolicy)]
public class InboxHub : Hub<IInboxHubClient>
{
    /// <summary>
    /// Conventional endpoint route for the inbox hub.
    /// </summary>
    public const string HubUrl = InboxNotificationConsts.HubRoute;
}
