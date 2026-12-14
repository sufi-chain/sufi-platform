using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Realtime;

/// <summary>
/// Establishes the ABP ambient <see cref="ICurrentPrincipalAccessor"/> for chat hub invocations.
/// <para>
/// A plain SignalR <see cref="Hub"/> does not flow <c>Context.User</c> into ABP's current-principal
/// accessor, so <c>ICurrentUser</c>/<c>IPermissionChecker</c> would otherwise be anonymous inside hub
/// methods (causing every authorization check to fail). When the connection itself is anonymous but
/// carries a valid hub ticket (e.g. Blazor Server loopback connections that cannot send the auth
/// cookie), the ticket principal is used instead.
/// </para>
/// </summary>
public class ChatHubCurrentPrincipalFilter : IHubFilter
{
    private const string ResolvedPrincipalItemKey = "SufiCom.Chat.Hub.ResolvedPrincipal";
    private const string TenantFallbackLoggedItemKey = "SufiCom.Chat.Hub.TenantFallbackLogged";

    public virtual async ValueTask<object?> InvokeMethodAsync(
        HubInvocationContext invocationContext,
        Func<HubInvocationContext, ValueTask<object?>> next)
    {
        return await InvokeWithAmbientIdentityAsync(
            invocationContext.Context,
            invocationContext.ServiceProvider,
            () => next(invocationContext));
    }

    public virtual async Task OnConnectedAsync(
        HubLifetimeContext context,
        Func<HubLifetimeContext, Task> next)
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
        var tenantId = ResolveTenantId(claimTenantId, currentTenant.Id);
        if (!claimTenantId.HasValue && currentTenant.Id.HasValue &&
            !context.Items.ContainsKey(TenantFallbackLoggedItemKey))
        {
            context.Items[TenantFallbackLoggedItemKey] = true;
            var logger = serviceProvider.GetRequiredService<ILogger<ChatHubCurrentPrincipalFilter>>();
            logger.LogInformation(
                "Chat hub principal has no tenant claim. Using request tenant {TenantId} so session lookup stays in the tenant database.",
                currentTenant.Id);
        }

        using (accessor.Change(principal))
        using (currentTenant.Change(tenantId))
        {
            return await next();
        }
    }

    /// <summary>
    /// A tenant-domain request already has <paramref name="requestTenantId"/> from host resolution.
    /// The circuit and hub ticket often omit <c>tenantid</c>, and replacing that tenant with null
    /// makes <c>JoinSessionGroupAsync</c> search the host database and deny the session.
    /// </summary>
    public static Guid? ResolveTenantId(Guid? claimTenantId, Guid? requestTenantId)
    {
        return claimTenantId ?? requestTenantId;
    }

    protected virtual ClaimsPrincipal ResolvePrincipal(HubCallerContext context, IServiceProvider serviceProvider)
    {
        if (context.Items.TryGetValue(ResolvedPrincipalItemKey, out var cached) &&
            cached is ClaimsPrincipal cachedPrincipal)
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
        if (!string.IsNullOrEmpty(ticket))
        {
            var ticketPrincipal = serviceProvider
                .GetRequiredService<IChatHubTicketProtector>()
                .Unprotect(ticket);

            if (ticketPrincipal?.Identity?.IsAuthenticated == true)
            {
                context.Items[ResolvedPrincipalItemKey] = ticketPrincipal;
                return ticketPrincipal;
            }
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
