using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using Volo.Abp;
using Volo.Abp.AspNetCore.SignalR;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Realtime;

/// <summary>
/// Live ticket changes for board and ticket pages.
/// The connection stays anonymous so a Blazor Server circuit can present the same
/// protected hub ticket the chat hub already uses. Join methods enforce the
/// ticketing permission, the tenant, and project access.
/// </summary>
[AllowAnonymous]
[HubRoute(TicketingRealtimeRoutes.Hub)]
public class TicketingHub : AbpHub<ITicketingHubClient>
{
    protected ITicketingRealtimeAccessChecker Access { get; }

    protected ICurrentTenant TenantContext { get; }

    public TicketingHub(ITicketingRealtimeAccessChecker access, ICurrentTenant currentTenant)
    {
        Access = access;
        TenantContext = currentTenant;
    }

    public virtual async Task JoinTicketAsync(Guid ticketId)
    {
        if (!await Access.CanSubscribeToTicketAsync(ticketId))
        {
            throw new BusinessException(TicketingErrorCodes.RealtimeAccessDenied);
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, TicketingRealtimeGroups.Ticket(TenantContext.Id, ticketId));
    }

    public virtual Task LeaveTicketAsync(Guid ticketId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, TicketingRealtimeGroups.Ticket(TenantContext.Id, ticketId));

    public virtual async Task JoinProjectAsync(Guid projectId)
    {
        Guid? id = projectId == Guid.Empty ? null : projectId;
        if (!await Access.CanSubscribeToProjectAsync(id))
        {
            throw new BusinessException(TicketingErrorCodes.RealtimeAccessDenied);
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, TicketingRealtimeGroups.Project(TenantContext.Id, id));
    }

    public virtual Task LeaveProjectAsync(Guid projectId)
    {
        Guid? id = projectId == Guid.Empty ? null : projectId;
        return Groups.RemoveFromGroupAsync(Context.ConnectionId, TicketingRealtimeGroups.Project(TenantContext.Id, id));
    }
}
