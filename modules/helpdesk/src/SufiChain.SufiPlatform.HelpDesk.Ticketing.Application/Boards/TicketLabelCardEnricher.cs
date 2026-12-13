using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.Tags.Tags;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

/// <summary>
/// Puts ticket labels on a board card. Labels are tags in the ticket label scope.
/// </summary>
public class TicketLabelCardEnricher : ITicketBoardCardEnricher, ITransientDependency
{
    private readonly ITicketRepository _tickets;
    private readonly ITagLinkRepository _links;
    private readonly ITagRepository _tags;

    public TicketLabelCardEnricher(ITicketRepository tickets, ITagLinkRepository links, ITagRepository tags)
    {
        _tickets = tickets;
        _links = links;
        _tags = tags;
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

        var ids = cards.Select(card => card.TicketId).Distinct().ToList();
        var loaded = await _tickets.GetListAsync(
            ticket => ids.Contains(ticket.Id) && ticket.ProjectId == projectId,
            cancellationToken: cancellationToken);
        var allowed = loaded
            .Where(ticket => ticket.ProjectId == projectId)
            .Select(ticket => ticket.Id)
            .ToHashSet();
        if (allowed.Count == 0)
        {
            foreach (var card in cards)
            {
                card.Labels = [];
            }

            return;
        }

        var allowedIds = allowed.ToList();
        var links = await _links.GetListAsync(
            link => link.EntityType == TicketingConsts.TicketLabelEntityType && allowedIds.Contains(link.EntityId),
            cancellationToken: cancellationToken);
        var tagIds = links
            .Where(link => link.EntityType == TicketingConsts.TicketLabelEntityType && allowed.Contains(link.EntityId))
            .Select(link => link.TagId)
            .Distinct()
            .ToList();
        var tags = tagIds.Count == 0
            ? []
            : await _tags.GetListAsync(tag => tagIds.Contains(tag.Id), cancellationToken: cancellationToken);
        var names = tags
            .Where(tag => string.Equals(tag.Scope, TicketingConsts.TicketLabelScope, StringComparison.Ordinal))
            .ToDictionary(tag => tag.Id, tag => tag.Name);
        var labelsByTicket = new Dictionary<Guid, List<string>>();
        foreach (var link in links)
        {
            if (!allowed.Contains(link.EntityId) || !names.TryGetValue(link.TagId, out var name) || string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            if (!labelsByTicket.TryGetValue(link.EntityId, out var list))
            {
                list = [];
                labelsByTicket[link.EntityId] = list;
            }

            if (!list.Contains(name, StringComparer.Ordinal))
            {
                list.Add(name);
            }
        }

        foreach (var card in cards)
        {
            card.Labels = labelsByTicket.TryGetValue(card.TicketId, out var labels)
                ? labels.OrderBy(label => label, StringComparer.Ordinal).ToList()
                : [];
        }
    }
}
