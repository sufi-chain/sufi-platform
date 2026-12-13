using SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Budgets;

/// <summary>
/// Maps a ticket to its epic once issue types publish membership.
/// A child link wins over the epic ticket mapping itself.
/// </summary>
public static class HelpDeskBudgetEpicIndex
{
    public static IReadOnlyDictionary<Guid, Guid> ByTicket(IEnumerable<TicketEpicMembership> memberships)
    {
        var map = new Dictionary<Guid, Guid>();
        foreach (var membership in memberships)
        {
            if (membership.EpicTicketId == Guid.Empty)
            {
                continue;
            }

            if (!map.ContainsKey(membership.EpicTicketId))
            {
                map[membership.EpicTicketId] = membership.EpicTicketId;
            }

            foreach (var childId in membership.ChildTicketIds)
            {
                if (childId != Guid.Empty)
                {
                    map[childId] = membership.EpicTicketId;
                }
            }
        }

        return map;
    }

    /// <summary>
    /// Fills tickets the membership source did not name by walking parent links to the nearest epic.
    /// A published membership wins. Cycles stop the walk.
    /// </summary>
    public static IReadOnlyDictionary<Guid, Guid> WithParents(
        IReadOnlyDictionary<Guid, Guid> published,
        IEnumerable<(Guid Id, Guid? ParentId, bool IsEpic)> tickets)
    {
        var map = new Dictionary<Guid, Guid>(published);
        var parentOf = new Dictionary<Guid, Guid?>();
        var epics = new HashSet<Guid>();
        foreach (var ticket in tickets)
        {
            if (ticket.Id == Guid.Empty)
            {
                continue;
            }

            parentOf[ticket.Id] = ticket.ParentId is { } parent && parent != Guid.Empty ? parent : null;
            if (ticket.IsEpic)
            {
                epics.Add(ticket.Id);
            }
        }

        foreach (var id in parentOf.Keys)
        {
            if (map.ContainsKey(id))
            {
                continue;
            }

            var seen = new HashSet<Guid>();
            var current = id;
            while (seen.Add(current))
            {
                if (epics.Contains(current))
                {
                    map[id] = current;
                    break;
                }

                if (!parentOf.TryGetValue(current, out var parent) || parent is not { } next)
                {
                    break;
                }

                current = next;
            }
        }

        return map;
    }
}
