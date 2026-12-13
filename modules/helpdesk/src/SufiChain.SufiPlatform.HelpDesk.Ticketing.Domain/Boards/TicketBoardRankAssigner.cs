using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using Volo.Abp.Domain.Services;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

/// <summary>
/// Gives a new ticket a rank at the end of its status column. A ticket that already has a rank is left alone.
/// </summary>
public class TicketBoardRankAssigner : DomainService
{
    private readonly ITicketRepository _tickets;

    public TicketBoardRankAssigner(ITicketRepository tickets)
    {
        _tickets = tickets;
    }

    public virtual async Task AssignInitialAsync(Ticket ticket, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(ticket.BoardRank))
        {
            return;
        }

        var last = await _tickets.FindLastBoardRankAsync(
            ticket.ProjectId,
            ticket.WorkflowStatusId,
            ticket.Id,
            cancellationToken);
        ticket.SetBoardRank(BoardRank.Append(last));
    }
}
