using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace SufiChain.SufiPlatform.SufiCom.Inbox;

public class InboxHubAuthorizationHandler : AuthorizationHandler<InboxHubAuthorizationRequirement>
{
    protected IInboxHubTicketProtector TicketProtector { get; }

    public InboxHubAuthorizationHandler(IInboxHubTicketProtector ticketProtector)
    {
        TicketProtector = ticketProtector;
    }

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        InboxHubAuthorizationRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        if (context.Resource is not HttpContext httpContext)
        {
            return Task.CompletedTask;
        }

        var ticket = ReadTicket(httpContext);
        if (string.IsNullOrEmpty(ticket))
        {
            return Task.CompletedTask;
        }

        var principal = TicketProtector.Unprotect(ticket);
        if (principal?.Identity?.IsAuthenticated != true)
        {
            return Task.CompletedTask;
        }

        httpContext.User = principal;
        context.Succeed(requirement);
        return Task.CompletedTask;
    }

    protected virtual string? ReadTicket(HttpContext httpContext)
    {
        if (httpContext.Request.Query.TryGetValue("access_token", out var queryToken) &&
            !string.IsNullOrEmpty(queryToken))
        {
            return queryToken.ToString();
        }

        var authorization = httpContext.Request.Headers.Authorization.ToString();
        if (authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return authorization["Bearer ".Length..].Trim();
        }

        return null;
    }
}

public class InboxHubAuthorizationRequirement : IAuthorizationRequirement
{
}
