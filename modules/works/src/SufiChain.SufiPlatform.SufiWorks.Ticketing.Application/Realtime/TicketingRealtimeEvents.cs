using SufiChain.SufiPlatform.SufiWorks.Ticketing.ETOs;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Realtime;

public static class TicketingRealtimeEvents
{
    public static TicketingRealtimeEventDto Created(TicketCreatedEto eto) =>
        From(eto, TicketingRealtimeKind.Created, previousWorkflowStatusId: null, eto.WorkflowStatusId);

    public static TicketingRealtimeEventDto Transitioned(TicketStatusChangedEto eto) =>
        From(eto, TicketingRealtimeKind.Transitioned, eto.PreviousWorkflowStatusId, eto.NewWorkflowStatusId);

    public static TicketingRealtimeEventDto Moved(TicketMovedEto eto)
    {
        var dto = From(eto, TicketingRealtimeKind.Moved, eto.PreviousWorkflowStatusId, eto.WorkflowStatusId);
        dto.Rank = eto.ToRank;
        dto.LeftProject = eto.LeftProject;
        dto.PreviousProjectId = eto.PreviousProjectId;
        return dto;
    }

    public static TicketingRealtimeEventDto Updated(Ticket ticket, DateTime occurredAt) =>
        FromTicket(ticket, TicketingRealtimeKind.Updated, occurredAt);

    public static TicketingRealtimeEventDto Deleted(Ticket ticket, DateTime occurredAt) =>
        FromTicket(ticket, TicketingRealtimeKind.Deleted, occurredAt);

    private static TicketingRealtimeEventDto FromTicket(Ticket ticket, TicketingRealtimeKind kind, DateTime occurredAt)
    {
        return new TicketingRealtimeEventDto
        {
            Kind = kind,
            TicketId = ticket.Id,
            TicketNumber = ticket.Number,
            ProjectId = ticket.ProjectId,
            TenantId = ticket.TenantId,
            WorkflowStatusId = ticket.WorkflowStatusId,
            Rank = ticket.BoardRank,
            OccurredAt = occurredAt
        };
    }

    private static TicketingRealtimeEventDto From(
        TicketEto eto,
        TicketingRealtimeKind kind,
        Guid? previousWorkflowStatusId,
        Guid workflowStatusId)
    {
        return new TicketingRealtimeEventDto
        {
            Kind = kind,
            TicketId = eto.TicketId,
            TicketNumber = eto.TicketNumber,
            ProjectId = eto.ProjectId,
            TenantId = eto.TenantId,
            WorkflowStatusId = workflowStatusId,
            PreviousWorkflowStatusId = previousWorkflowStatusId,
            OccurredAt = eto.OccurredAt
        };
    }
}
