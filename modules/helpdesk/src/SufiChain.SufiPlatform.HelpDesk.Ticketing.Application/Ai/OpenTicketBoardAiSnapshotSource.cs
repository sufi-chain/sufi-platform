using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Ai;

/// <summary>
/// Reads open tickets for a project until a board column model supplies a replacement source.
/// </summary>
public class OpenTicketBoardAiSnapshotSource : ITicketBoardAiSnapshotSource, ITransientDependency
{
    public const int CardCap = 50;

    private readonly ITicketRepository _tickets;
    private readonly ITicketWorkflowRepository _workflows;

    public OpenTicketBoardAiSnapshotSource(ITicketRepository tickets, ITicketWorkflowRepository workflows)
    {
        _tickets = tickets;
        _workflows = workflows;
    }

    public virtual async Task<TicketBoardAiSnapshot> GetAsync(TicketBoardAiToolInput input, CancellationToken cancellationToken = default)
    {
        var tickets = await _tickets.GetOpenTicketsForAutomationAsync(input.ProjectId, CardCap, cancellationToken);
        var statuses = await _workflows.GetStatusesByIdsAsync(
            tickets.Select(ticket => ticket.WorkflowStatusId).Distinct().ToList(),
            cancellationToken);
        var keys = statuses.ToDictionary(status => status.Id, status => status.Key);
        return new TicketBoardAiSnapshot
        {
            ProjectId = input.ProjectId,
            BoardId = input.BoardId,
            Cards = tickets.Select(ticket => Map(ticket, keys)).ToList()
        };
    }

    private static TicketBoardAiCard Map(Ticket ticket, IReadOnlyDictionary<Guid, string> keys)
    {
        var status = ticket.TryGetBoundStatus();
        var key = status?.Key;
        if (string.IsNullOrWhiteSpace(key))
        {
            keys.TryGetValue(ticket.WorkflowStatusId, out key);
        }

        return new TicketBoardAiCard
        {
            TicketId = ticket.Id,
            Number = ticket.Number,
            Subject = ticket.Subject,
            StatusKey = key ?? string.Empty,
            AssigneeId = ticket.AssignedAgentId,
            OpenedAt = ticket.CreationTime,
            DueAt = ticket.ResolutionDueAt
        };
    }
}
