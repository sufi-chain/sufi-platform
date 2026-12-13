using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Links;

/// <summary>
/// Puts a link count on board cards. The board page layout is unchanged.
/// </summary>
public class TicketIssueLinkCardEnricher : ITicketBoardCardEnricher, ITransientDependency
{
    private readonly ITicketIssueLinkRepository _links;

    public TicketIssueLinkCardEnricher(ITicketIssueLinkRepository links)
    {
        _links = links;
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

        var counts = await _links.CountByTicketsAsync(cards.Select(card => card.TicketId).ToList(), cancellationToken);
        foreach (var card in cards)
        {
            card.LinkCount = counts.TryGetValue(card.TicketId, out var count) ? count : 0;
        }
    }
}
