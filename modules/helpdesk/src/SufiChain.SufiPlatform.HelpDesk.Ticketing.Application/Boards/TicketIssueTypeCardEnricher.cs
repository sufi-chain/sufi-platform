using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

/// <summary>
/// Puts the issue-type icon on a card. Labels stay with a later enricher.
/// </summary>
public class TicketIssueTypeCardEnricher : ITicketBoardCardEnricher, ITransientDependency
{
    private readonly ITicketRepository _tickets;
    private readonly ITicketIssueTypeRepository _issueTypes;

    public TicketIssueTypeCardEnricher(ITicketRepository tickets, ITicketIssueTypeRepository issueTypes)
    {
        _tickets = tickets;
        _issueTypes = issueTypes;
    }

    public async Task EnrichAsync(
        Guid projectId,
        IList<TicketBoardCardModelDto> cards,
        CancellationToken cancellationToken = default)
    {
        if (cards.Count == 0)
        {
            return;
        }

        var ids = cards.Select(card => card.TicketId).ToList();
        var tickets = await _tickets.GetListAsync(
            ticket => ids.Contains(ticket.Id) && ticket.ProjectId == projectId,
            cancellationToken: cancellationToken);
        var types = await _issueTypes.GetListByProjectAsync(projectId, cancellationToken);
        var icons = types.ToDictionary(type => type.Id, type => type.Icon);
        var issueTypeByTicket = tickets.ToDictionary(ticket => ticket.Id, ticket => ticket.IssueTypeId);
        foreach (var card in cards)
        {
            if (!issueTypeByTicket.TryGetValue(card.TicketId, out var issueTypeId) || issueTypeId is not Guid typeId)
            {
                continue;
            }

            if (icons.TryGetValue(typeId, out var icon) && !string.IsNullOrWhiteSpace(icon))
            {
                card.TypeIcon = icon;
            }
        }
    }
}
