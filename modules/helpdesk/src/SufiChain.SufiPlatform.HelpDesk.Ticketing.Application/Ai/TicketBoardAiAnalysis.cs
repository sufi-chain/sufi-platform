namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Ai;

/// <summary>
/// Read-only board facts. The methods do not assign, move, or otherwise change cards.
/// </summary>
public static class TicketBoardAiAnalysis
{
    public const int DefaultStuckAfterDays = 7;
    public const int MinStuckAfterDays = 1;
    public const int MaxStuckAfterDays = 90;

    public static int ClampStuckAfterDays(int days)
    {
        if (days < MinStuckAfterDays)
        {
            return DefaultStuckAfterDays;
        }

        return days > MaxStuckAfterDays ? MaxStuckAfterDays : days;
    }

    public static TicketBoardAiSummaryDto Summarize(TicketBoardAiSnapshot snapshot, DateTime utcNow, int stuckAfterDays)
    {
        var marked = Mark(snapshot, utcNow, stuckAfterDays);
        return new TicketBoardAiSummaryDto
        {
            Available = true,
            ProjectId = snapshot.ProjectId,
            BoardId = snapshot.BoardId,
            CardCount = marked.Count,
            OverdueCount = marked.Count(card => card.Overdue),
            StuckCount = marked.Count(card => card.Stuck),
            UnassignedCount = marked.Count(card => card.Card.AssigneeId == null),
            ByStatus = marked
                .GroupBy(card => string.IsNullOrWhiteSpace(card.Card.StatusKey) ? "?" : card.Card.StatusKey)
                .OrderBy(group => group.Key, StringComparer.Ordinal)
                .Select(group => new TicketBoardAiStatusCountDto { StatusKey = group.Key, Count = group.Count() })
                .ToList()
        };
    }

    public static TicketBoardAiAttentionDto FindStuckOrOverdue(TicketBoardAiSnapshot snapshot, DateTime utcNow, int stuckAfterDays)
    {
        var marked = Mark(snapshot, utcNow, stuckAfterDays);
        return new TicketBoardAiAttentionDto
        {
            Available = true,
            Overdue = marked.Where(card => card.Overdue).Select(card => ToAttention(card.Card)).ToList(),
            Stuck = marked.Where(card => card.Stuck).Select(card => ToAttention(card.Card)).ToList()
        };
    }

    public static TicketBoardAiRebalanceDto SuggestRebalance(TicketBoardAiSnapshot snapshot)
    {
        var cards = snapshot.Cards ?? new List<TicketBoardAiCard>();
        var groups = cards
            .GroupBy(card => card.AssigneeId)
            .Select(group => new AssigneeLoad(group.Key, group.OrderBy(card => card.OpenedAt).ThenBy(card => card.Number, StringComparer.Ordinal).ToList()))
            .ToList();
        var result = new TicketBoardAiRebalanceDto { Available = true };
        if (groups.Count < 2)
        {
            return result;
        }

        var busiest = groups
            .OrderByDescending(group => group.Cards.Count)
            .ThenBy(group => group.AssigneeId.HasValue ? 0 : 1)
            .ThenBy(group => group.AssigneeId)
            .First();
        var lightest = groups
            .OrderBy(group => group.Cards.Count)
            .ThenBy(group => group.AssigneeId.HasValue ? 0 : 1)
            .ThenBy(group => group.AssigneeId)
            .First();
        if (busiest.AssigneeId == lightest.AssigneeId || busiest.Cards.Count < lightest.Cards.Count + 2 || busiest.Cards.Count == 0)
        {
            return result;
        }

        var moving = busiest.Cards[0];
        result.Moves.Add(new TicketBoardAiRebalanceMoveDto
        {
            TicketId = moving.TicketId,
            Number = moving.Number,
            FromAssigneeId = busiest.AssigneeId,
            ToAssigneeId = lightest.AssigneeId,
            FromCount = busiest.Cards.Count,
            ToCount = lightest.Cards.Count
        });
        return result;
    }

    private static List<MarkedCard> Mark(TicketBoardAiSnapshot snapshot, DateTime utcNow, int stuckAfterDays)
    {
        var days = ClampStuckAfterDays(stuckAfterDays);
        var stuckBefore = utcNow.AddDays(-days);
        return (snapshot.Cards ?? new List<TicketBoardAiCard>())
            .Select(card => new MarkedCard(
                card,
                card.DueAt != null && card.DueAt.Value < utcNow,
                card.OpenedAt != default && card.OpenedAt <= stuckBefore))
            .ToList();
    }

    private static TicketBoardAiAttentionCardDto ToAttention(TicketBoardAiCard card) => new()
    {
        TicketId = card.TicketId,
        Number = card.Number,
        Subject = card.Subject,
        StatusKey = card.StatusKey,
        AssigneeId = card.AssigneeId,
        DueAt = card.DueAt,
        OpenedAt = card.OpenedAt
    };

    private sealed record MarkedCard(TicketBoardAiCard Card, bool Overdue, bool Stuck);

    private sealed record AssigneeLoad(Guid? AssigneeId, List<TicketBoardAiCard> Cards);
}
