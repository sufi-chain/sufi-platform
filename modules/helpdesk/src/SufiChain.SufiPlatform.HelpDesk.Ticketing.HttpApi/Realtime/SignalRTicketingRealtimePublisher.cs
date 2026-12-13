using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Realtime;

public class SignalRTicketingRealtimePublisher : ITicketingRealtimePublisher, ITransientDependency
{
    private readonly IHubContext<TicketingHub, ITicketingHubClient> _hub;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly ILogger<SignalRTicketingRealtimePublisher> _logger;

    public SignalRTicketingRealtimePublisher(
        IHubContext<TicketingHub, ITicketingHubClient> hub,
        IUnitOfWorkManager unitOfWorkManager,
        ILogger<SignalRTicketingRealtimePublisher> logger)
    {
        _hub = hub;
        _unitOfWorkManager = unitOfWorkManager;
        _logger = logger;
    }

    public virtual Task PublishAsync(TicketingRealtimeEventDto change, CancellationToken cancellationToken = default)
    {
        var uow = _unitOfWorkManager.Current;
        if (uow == null)
        {
            return BroadcastAsync(change);
        }

        uow.OnCompleted(() => BroadcastAsync(change));
        return Task.CompletedTask;
    }

    protected virtual async Task BroadcastAsync(TicketingRealtimeEventDto change)
    {
        var ticketGroup = TicketingRealtimeGroups.Ticket(change.TenantId, change.TicketId);
        var projectGroups = TicketingRealtimeGroups.ProjectAudiences(change);
        _logger.LogDebug(
            "Publishing {Kind} for ticket {TicketId} to {TicketGroup} and {ProjectGroups}.",
            change.Kind,
            change.TicketId,
            ticketGroup,
            projectGroups);
        await _hub.Clients.Group(ticketGroup).TicketChanged(change);
        foreach (var projectGroup in projectGroups)
        {
            await _hub.Clients.Group(projectGroup).TicketChanged(change);
        }
    }
}
