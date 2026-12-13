using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;
using SufiChain.SufiPlatform.Tags.Tags;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Collaboration;

/// <summary>
/// Fills <c>LabelNames</c> from ticket tag links when the column is still null.
/// Tickets that already have search text are left alone, so running it again changes nothing.
/// </summary>
public class TicketLabelNameBackfill : ITransientDependency
{
    private readonly ITicketRepository _tickets;
    private readonly ITagRepository _tags;
    private readonly ITagLinkRepository _links;
    private readonly ICurrentTenant _tenant;

    public TicketLabelNameBackfill(
        ITicketRepository tickets,
        ITagRepository tags,
        ITagLinkRepository links,
        ICurrentTenant tenant)
    {
        _tickets = tickets;
        _tags = tags;
        _links = links;
        _tenant = tenant;
    }

    public virtual async Task<int> FillMissingAsync(CancellationToken cancellationToken = default)
    {
        var links = await LinksAsync(cancellationToken);
        var ids = links
            .Where(link => link.EntityType == TicketingConsts.TicketLabelEntityType && link.TicketId != Guid.Empty)
            .Select(link => link.TicketId)
            .Distinct()
            .ToList();
        if (ids.Count == 0)
        {
            return 0;
        }

        var missing = await _tickets.ListMissingLabelNamesAsync(ids, cancellationToken);
        var names = NamesForMissingTickets(links, missing.Select(ticket => ticket.Id).ToHashSet());
        var updated = 0;
        foreach (var ticket in missing)
        {
            if (ticket.LabelNames != null || !names.TryGetValue(ticket.Id, out var tagNames))
            {
                continue;
            }

            ticket.SetLabelNames(tagNames);
            if (ticket.LabelNames == null)
            {
                continue;
            }

            await _tickets.UpdateAsync(ticket, autoSave: true, cancellationToken: cancellationToken);
            updated++;
        }

        return updated;
    }

    public static Dictionary<Guid, List<string>> NamesForMissingTickets(
        IEnumerable<(Guid TicketId, string? EntityType, string? TagName)> links,
        IReadOnlySet<Guid> missingTicketIds)
    {
        var names = new Dictionary<Guid, List<string>>();
        foreach (var link in links)
        {
            if (link.TicketId == Guid.Empty || !missingTicketIds.Contains(link.TicketId))
            {
                continue;
            }

            if (!string.Equals(link.EntityType, TicketingConsts.TicketLabelEntityType, StringComparison.Ordinal))
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(link.TagName) || TicketJqlLabels.Normalize(link.TagName).Length == 0)
            {
                continue;
            }

            if (!names.TryGetValue(link.TicketId, out var list))
            {
                list = [];
                names[link.TicketId] = list;
            }

            list.Add(link.TagName.Trim());
        }

        return names;
    }

    private async Task<List<(Guid TicketId, string? EntityType, string? TagName)>> LinksAsync(CancellationToken cancellationToken)
    {
        var tags = await _tags.GetListByScopeAsync(TicketingConsts.TicketLabelScope, _tenant.Id, cancellationToken);
        var links = new List<(Guid TicketId, string? EntityType, string? TagName)>();
        foreach (var tag in tags)
        {
            if (!string.Equals(tag.Scope, TicketingConsts.TicketLabelScope, StringComparison.Ordinal))
            {
                continue;
            }

            var tagged = await _links.GetListByTagAsync(tag.Id, _tenant.Id, cancellationToken);
            links.AddRange(tagged.Select(link => (link.EntityId, (string?)link.EntityType, (string?)tag.Name)));
        }

        return links;
    }
}
