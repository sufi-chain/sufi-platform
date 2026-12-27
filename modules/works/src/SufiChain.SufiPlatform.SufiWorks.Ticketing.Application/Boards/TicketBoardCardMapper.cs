using SufiChain.SufiPlatform.SufiWorks.Ticketing.Boards;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Boards;

public static class TicketBoardCardMapper
{
    public static TicketBoardCardModelDto FromTicket(
        Ticket ticket,
        IReadOnlyDictionary<string, string?>? customFields)
    {
        return new TicketBoardCardModelDto
        {
            TicketId = ticket.Id,
            Key = ticket.Number,
            Title = ticket.Subject,
            Priority = ticket.Priority,
            AssignedAgentId = ticket.AssignedAgentId,
            DueDate = ticket.DueDate,
            EstimatePoints = ticket.StoryPoints,
            RemainingEstimateMinutes = ticket.RemainingEstimateMinutes,
            SlaStatus = ticket.SlaStatus,
            SlaDueAt = ticket.ResolutionDueAt,
            CustomFields = customFields == null
                ? new Dictionary<string, string?>()
                : new Dictionary<string, string?>(customFields, StringComparer.Ordinal)
        };
    }
}
