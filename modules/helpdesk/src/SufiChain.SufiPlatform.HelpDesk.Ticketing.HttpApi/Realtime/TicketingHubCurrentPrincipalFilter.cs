using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Realtime;

/// <summary>
/// Puts the caller into ABP's current principal for hub methods.
/// Blazor Server opens the socket from the circuit, which cannot send the auth cookie,
/// and instead sends the chat hub ticket.
/// </summary>
public class TicketingHubCurrentPrincipalFilter : IHubFilter
{
    private const string ResolvedPrincipalItemKey = "SufiHelpDesk.Ticketing.Hub.ResolvedPrincipal";

    public virtual async ValueTask<object?> InvokeMethodAsync(
        HubInvocationContext invocationContext,
        Func<HubInvocationContext, ValueTask<object?>> next)
    {
        return await InvokeWithAmbientIdentityAsync(
            invocationContext.Context,
            invocationContext.ServiceProvider,
            () => next(invocationContext));
    }

    public virtual async Task OnConnectedAsync(HubLifetimeContext context, Func<HubLifetimeContext, Task> next)
    {
        await InvokeWithAmbientIdentityAsync(
            context.Context,
            context.ServiceProvider,
            async () =>
            {
                await next(context);
                return (object?)null;
            });
    }

    protected virtual async ValueTask<object?> InvokeWithAmbientIdentityAsync(
        HubCallerContext context,
        IServiceProvider serviceProvider,
        Func<ValueTask<object?>> next)
    {
        var principal = ResolvePrincipal(context, serviceProvider);
        var accessor = serviceProvider.GetRequiredService<ICurrentPrincipalAccessor>();
        var currentTenant = serviceProvider.GetRequiredService<ICurrentTenant>();
        var claimTenantId = FindTenantId(principal);
        var tenantId = claimTenantId ?? currentTenant.Id;

        using (accessor.Change(principal))
        using (currentTenant.Change(tenantId))
        {
            return await next();
        }
    }

    protected virtual ClaimsPrincipal ResolvePrincipal(HubCallerContext context, IServiceProvider serviceProvider)
    {
        if (context.Items.TryGetValue(ResolvedPrincipalItemKey, out var cached) && cached is ClaimsPrincipal cachedPrincipal)
        {
            return cachedPrincipal;
        }

        var principal = context.User;
        if (principal?.Identity?.IsAuthenticated == true)
        {
            context.Items[ResolvedPrincipalItemKey] = principal;
            return principal;
        }

        var ticket = ReadTicket(context);
        var protector = serviceProvider.GetService<IChatHubTicketProtector>();
        if (!string.IsNullOrEmpty(ticket) && protector != null)
        {
            var ticketPrincipal = protector.Unprotect(ticket);
            if (ticketPrincipal?.Identity?.IsAuthenticated == true)
            {
                context.Items[ResolvedPrincipalItemKey] = ticketPrincipal;
                return ticketPrincipal;
            }

            var logger = serviceProvider.GetService<ILogger<TicketingHubCurrentPrincipalFilter>>();
            logger?.LogDebug("Ticketing hub ticket was present but could not be read.");
        }

        return principal ?? new ClaimsPrincipal(new ClaimsIdentity());
    }

    protected virtual Guid? FindTenantId(ClaimsPrincipal principal)
    {
        var value = principal.FindFirst(AbpClaimTypes.TenantId)?.Value;
        return Guid.TryParse(value, out var tenantId) ? tenantId : null;
    }

    protected virtual string? ReadTicket(HubCallerContext context)
    {
        var httpContext = context.GetHttpContext();
        if (httpContext == null)
        {
            return null;
        }

        if (httpContext.Request.Query.TryGetValue("access_token", out var queryToken) && !string.IsNullOrEmpty(queryToken))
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
