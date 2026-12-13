namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Links;

public static class TicketIssueLinkCounts
{
    public static Dictionary<Guid, int> Count(
        IEnumerable<(Guid SourceTicketId, Guid TargetTicketId)> links,
        IReadOnlyCollection<Guid> ticketIds)
    {
        var wanted = ticketIds as HashSet<Guid> ?? ticketIds.ToHashSet();
        var counts = new Dictionary<Guid, int>();
        foreach (var (sourceTicketId, targetTicketId) in links)
        {
            Add(counts, wanted, sourceTicketId);
            if (targetTicketId != sourceTicketId)
            {
                Add(counts, wanted, targetTicketId);
            }
        }

        return counts;
    }

    private static void Add(Dictionary<Guid, int> counts, HashSet<Guid> wanted, Guid ticketId)
    {
        if (!wanted.Contains(ticketId))
        {
            return;
        }

        counts[ticketId] = counts.TryGetValue(ticketId, out var current) ? current + 1 : 1;
    }
}
