using Microsoft.AspNetCore.Components.Authorization;
using SufiChain.SufiPlatform.SufiCom.Blazor.Services;
using SufiChain.SufiPlatform.SufiCom.Inbox;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Server.Services;

public class ServerInboxHubConnectionAccessTokenProvider : IInboxHubConnectionAccessTokenProvider
{
    protected AuthenticationStateProvider AuthenticationStateProvider { get; }

    protected IInboxHubTicketProtector TicketProtector { get; }

    public ServerInboxHubConnectionAccessTokenProvider(
        AuthenticationStateProvider authenticationStateProvider,
        IInboxHubTicketProtector ticketProtector)
    {
        AuthenticationStateProvider = authenticationStateProvider;
        TicketProtector = ticketProtector;
    }

    public virtual async Task<string?> GetAccessTokenAsync()
    {
        var state = await AuthenticationStateProvider.GetAuthenticationStateAsync();
        return state.User.Identity?.IsAuthenticated == true
            ? TicketProtector.Protect(state.User)
            : null;
    }
}
