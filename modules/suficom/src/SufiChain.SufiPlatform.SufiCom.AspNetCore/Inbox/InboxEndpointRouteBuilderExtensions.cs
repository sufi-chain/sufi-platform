using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace SufiChain.SufiPlatform.SufiCom.Inbox;

/// <summary>
/// Endpoint routing extensions for the inbox SignalR hub.
/// </summary>
public static class InboxEndpointRouteBuilderExtensions
{
    /// <summary>
    /// Maps the inbox notification hub at <see cref="InboxNotificationConsts.HubRoute"/>.
    /// </summary>
    public static IEndpointRouteBuilder MapInboxHub(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapHub<InboxHub>(InboxNotificationConsts.HubRoute);
        return endpoints;
    }
}
