namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;

public sealed class TicketEpicWork
{
    public Guid TicketId { get; init; }

    public decimal StoryPoints { get; init; }

    public int OriginalEstimateMinutes { get; init; }

    public bool IsDone { get; init; }
}

public sealed class TicketEpicProgress
{
    public Guid EpicTicketId { get; init; }

    public string Subject { get; init; } = string.Empty;

    public int ChildCount { get; init; }

    public int DoneCount { get; init; }

    public decimal TotalPoints { get; init; }

    public decimal DonePoints { get; init; }

    public int TotalEstimateMinutes { get; init; }

    public int DoneEstimateMinutes { get; init; }

    public decimal ProgressPercent { get; init; }
}

public static class TicketEpicProgressCalculator
{
    public static IReadOnlyList<TicketEpicProgress> Calculate(
        IReadOnlyList<TicketEpicMembership> memberships,
        IReadOnlyDictionary<Guid, TicketEpicWork> work)
    {
        var results = new List<TicketEpicProgress>(memberships.Count);
        foreach (var membership in memberships)
        {
            var children = membership.ChildTicketIds
                .Distinct()
                .Select(id => work.TryGetValue(id, out var item) ? item : null)
                .Where(item => item != null)
                .Cast<TicketEpicWork>()
                .ToList();
            var totalPoints = children.Sum(item => item.StoryPoints);
            var donePoints = children.Where(item => item.IsDone).Sum(item => item.StoryPoints);
            var doneCount = children.Count(item => item.IsDone);
            decimal percent;
            if (totalPoints > 0m)
            {
                percent = donePoints / totalPoints * 100m;
            }
            else if (children.Count > 0)
            {
                percent = doneCount / (decimal)children.Count * 100m;
            }
            else
            {
                percent = 0m;
            }

            results.Add(new TicketEpicProgress
            {
                EpicTicketId = membership.EpicTicketId,
                Subject = membership.EpicSubject,
                ChildCount = children.Count,
                DoneCount = doneCount,
                TotalPoints = decimal.Round(totalPoints, 2, MidpointRounding.AwayFromZero),
                DonePoints = decimal.Round(donePoints, 2, MidpointRounding.AwayFromZero),
                TotalEstimateMinutes = children.Sum(item => item.OriginalEstimateMinutes),
                DoneEstimateMinutes = children.Where(item => item.IsDone).Sum(item => item.OriginalEstimateMinutes),
                ProgressPercent = decimal.Round(percent, 1, MidpointRounding.AwayFromZero)
            });
        }

        return results;
    }
}
