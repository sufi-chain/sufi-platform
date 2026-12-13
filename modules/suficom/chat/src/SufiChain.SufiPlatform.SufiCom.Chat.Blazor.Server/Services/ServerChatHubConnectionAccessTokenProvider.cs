using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Server.Services;

/// <summary>
/// Server-side access token provider for SignalR hub connections.
/// <para>
/// On Blazor Server the hub connection is opened from the server process during an interactive circuit,
/// where <c>IHttpContextAccessor.HttpContext</c> is null and there is no OAuth access token (cookie auth).
/// We therefore read the authenticated user from the circuit's <see cref="AuthenticationStateProvider"/>
/// and mint a short-lived protected ticket that the hub validates server-side.
/// </para>
/// </summary>
public class ServerChatHubConnectionAccessTokenProvider : IChatHubConnectionAccessTokenProvider
{
    protected AuthenticationStateProvider AuthenticationStateProvider { get; }

    protected IChatHubTicketProtector TicketProtector { get; }

    protected ILogger<ServerChatHubConnectionAccessTokenProvider> Logger { get; }

    public ServerChatHubConnectionAccessTokenProvider(
        AuthenticationStateProvider authenticationStateProvider,
        IChatHubTicketProtector ticketProtector,
        ILogger<ServerChatHubConnectionAccessTokenProvider> logger)
    {
        AuthenticationStateProvider = authenticationStateProvider;
        TicketProtector = ticketProtector;
        Logger = logger;
    }

    public virtual async Task<string?> GetAccessTokenAsync()
    {
        var state = await AuthenticationStateProvider.GetAuthenticationStateAsync();
        if (state.User.Identity?.IsAuthenticated != true)
        {
            Logger.LogWarning(
                "Chat hub access token skipped: AuthenticationState is not authenticated. Hub joins that require ICurrentUser will fail.");
            return null;
        }

        var ticket = TicketProtector.Protect(state.User);
        if (string.IsNullOrEmpty(ticket))
        {
            Logger.LogWarning(
                "Chat hub access token skipped: IChatHubTicketProtector.Protect returned null (is NullChatHubTicketProtector still registered?).");
            return null;
        }

        Logger.LogDebug("Chat hub access token minted for authenticated circuit user.");
        return ticket;
    }
}
