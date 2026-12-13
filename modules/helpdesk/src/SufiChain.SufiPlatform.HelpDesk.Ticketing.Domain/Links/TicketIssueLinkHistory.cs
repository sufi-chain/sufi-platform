using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using Volo.Abp.Data;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Links;

public static class TicketIssueLinkHistory
{
    public static void Record(
        Ticket ticket,
        Ticket other,
        TicketIssueLinkType type,
        TicketIssueLinkDirection directionFromThisTicket,
        TicketEventType eventType,
        DateTime occurredAt,
        Guid? actorUserId)
    {
        ticket.AddEvent(eventType, occurredAt, actorUserId, new ExtraPropertyDictionary
        {
            [TicketIssueLinkEventKeys.OtherTicketId] = other.Id.ToString("D"),
            [TicketIssueLinkEventKeys.OtherTicketNumber] = other.Number,
            [TicketIssueLinkEventKeys.LinkTypeKey] = type.Key,
            [TicketIssueLinkEventKeys.Direction] = directionFromThisTicket.ToString(),
            [TicketIssueLinkEventKeys.RelationName] = type.Name(directionFromThisTicket)
        });
    }
}
