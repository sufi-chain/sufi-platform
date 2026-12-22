using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

/// <summary>
/// Append-only timeline entry for a ticket.
/// </summary>
public class TicketEvent : AggregateRoot<Guid>, IMultiTenant, IHasExtraProperties
{
    public Guid? TenantId { get; protected set; }
    public Guid TicketId { get; protected set; }
    public TicketEventType EventType { get; protected set; }
    public DateTime OccurredAt { get; protected set; }
    public Guid? ActorUserId { get; protected set; }
    public Guid? FromStatusId { get; protected set; }
    public Guid? ToStatusId { get; protected set; }

    public virtual void SetStatusIds(Guid? fromStatusId, Guid toStatusId)
    {
        FromStatusId = fromStatusId;
        ToStatusId = toStatusId;
    }

    protected TicketEvent()
    {
    }

    public TicketEvent(
        Guid id,
        Guid ticketId,
        TicketEventType eventType,
        DateTime occurredAt,
        Guid? actorUserId = null,
        ExtraPropertyDictionary? extraProperties = null,
        Guid? tenantId = null)
        : base(id)
    {
        TenantId = tenantId;
        TicketId = ticketId;
        EventType = eventType;
        OccurredAt = occurredAt;
        ActorUserId = actorUserId;

        if (extraProperties != null)
        {
            foreach (var extraProperty in extraProperties)
            {
                ExtraProperties[extraProperty.Key] = extraProperty.Value;
            }
        }
    }
}
