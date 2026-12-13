using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.ETOs;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities.Events;
using Volo.Abp.EventBus;
using Volo.Abp.EventBus.Distributed;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Realtime;

public class TicketingRealtimeEventHandler :
    IDistributedEventHandler<TicketCreatedEto>,
    IDistributedEventHandler<TicketStatusChangedEto>,
    IDistributedEventHandler<TicketMovedEto>,
    ILocalEventHandler<EntityUpdatedEventData<Ticket>>,
    ILocalEventHandler<EntityDeletedEventData<Ticket>>,
    ITransientDependency
{
    private readonly ITicketingRealtimePublisher _publisher;
    private readonly ILogger<TicketingRealtimeEventHandler> _logger;

    public TicketingRealtimeEventHandler(
        ITicketingRealtimePublisher publisher,
        ILogger<TicketingRealtimeEventHandler> logger)
    {
        _publisher = publisher;
        _logger = logger;
    }

    public virtual Task HandleEventAsync(TicketCreatedEto eventData) =>
        PublishAsync(TicketingRealtimeEvents.Created(eventData));

    public virtual Task HandleEventAsync(TicketStatusChangedEto eventData) =>
        PublishAsync(TicketingRealtimeEvents.Transitioned(eventData));

    public virtual Task HandleEventAsync(TicketMovedEto eventData) =>
        PublishAsync(TicketingRealtimeEvents.Moved(eventData));

    public virtual Task HandleEventAsync(EntityUpdatedEventData<Ticket> eventData)
    {
        var ticket = eventData.Entity;
        var occurredAt = ticket.LastModificationTime ?? ticket.CreationTime;
        var change = TicketingRealtimeEvents.Updated(ticket, occurredAt);
        if (ticket.HasProjectMove && ticket.ProjectMovedFrom != ticket.ProjectId)
        {
            change.LeftProject = true;
            change.PreviousProjectId = ticket.ProjectMovedFrom;
        }

        ticket.ClearProjectMove();
        return PublishAsync(change);
    }

    public virtual Task HandleEventAsync(EntityDeletedEventData<Ticket> eventData)
    {
        var ticket = eventData.Entity;
        var occurredAt = ticket.DeletionTime ?? ticket.LastModificationTime ?? ticket.CreationTime;
        return PublishAsync(TicketingRealtimeEvents.Deleted(ticket, occurredAt));
    }

    private async Task PublishAsync(TicketingRealtimeEventDto change)
    {
        try
        {
            await _publisher.PublishAsync(change);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "Ticketing realtime publish failed for ticket {TicketId} ({Kind}).",
                change.TicketId,
                change.Kind);
        }
    }
}
