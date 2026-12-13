using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.IssueTypes;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

/// <summary>
/// Swimlane keys for the board page. None, assignee, priority, epic, and issue type are selectable.
/// The board calls <see cref="TicketBoardSwimlaneGrouper"/> and passes ancestors when the epic is not on the page.
/// </summary>
public static class TicketBoardSwimlaneKeys
{
    public const string None = "none";
    public const string Assignee = "assignee";
    public const string Priority = "priority";
    public const string Epic = "epic";
    public const string IssueType = "issue-type";

    public const string All = "all";
    public const string Unassigned = "unassigned";
    public const string NoEpic = "no-epic";
    public const string NoIssueType = "no-issue-type";

    public static IReadOnlyList<string> AllKeys { get; } =
    [
        None,
        Assignee,
        Priority,
        Epic,
        IssueType
    ];

    public static bool IsKnown(string? key) =>
        key is None or Assignee or Priority or Epic or IssueType;
}

public sealed class TicketSwimlaneCard
{
    public required Guid TicketId { get; init; }

    public Guid? IssueTypeId { get; init; }

    public TicketIssueTypeLevel? Level { get; init; }

    public Guid? ParentTicketId { get; init; }

    public Guid? AssigneeId { get; init; }

    public TicketPriority Priority { get; set; }
}

public sealed class TicketSwimlaneBucket
{
    public required string Key { get; init; }

    public Guid? EntityId { get; init; }

    public required IReadOnlyList<Guid> TicketIds { get; init; }
}

/// <summary>
/// Groups board cards into swimlanes. Pass ancestors in the relatives lookup when the epic
/// or parent is not one of the cards on the page. A cycle stops the epic walk.
/// </summary>
public static class TicketBoardSwimlaneGrouper
{
    public static IReadOnlyList<TicketSwimlaneBucket> Group(
        string swimlaneKey,
        IReadOnlyList<TicketSwimlaneCard> cards,
        IReadOnlyDictionary<Guid, TicketSwimlaneCard>? relatives = null)
    {
        if (!TicketBoardSwimlaneKeys.IsKnown(swimlaneKey))
        {
            throw new ArgumentOutOfRangeException(nameof(swimlaneKey), swimlaneKey, "Unknown swimlane.");
        }

        var lookup = new Dictionary<Guid, TicketSwimlaneCard>();
        if (relatives != null)
        {
            foreach (var relative in relatives.Values)
            {
                lookup[relative.TicketId] = relative;
            }
        }

        foreach (var card in cards)
        {
            lookup[card.TicketId] = card;
        }

        return swimlaneKey switch
        {
            TicketBoardSwimlaneKeys.None =>
            [
                Bucket(TicketBoardSwimlaneKeys.All, null, cards.Select(card => card.TicketId).ToList())
            ],
            TicketBoardSwimlaneKeys.Assignee => GroupBy(
                cards,
                card => card.AssigneeId?.ToString("D") ?? TicketBoardSwimlaneKeys.Unassigned,
                card => card.AssigneeId,
                TicketBoardSwimlaneKeys.Unassigned),
            TicketBoardSwimlaneKeys.Priority => GroupBy(
                cards,
                card => card.Priority.ToString(),
                _ => null,
                lastKey: null),
            TicketBoardSwimlaneKeys.IssueType => GroupBy(
                cards,
                card => card.IssueTypeId?.ToString("D") ?? TicketBoardSwimlaneKeys.NoIssueType,
                card => card.IssueTypeId,
                TicketBoardSwimlaneKeys.NoIssueType),
            _ => GroupBy(
                cards,
                card => ResolveEpicId(card, lookup)?.ToString("D") ?? TicketBoardSwimlaneKeys.NoEpic,
                card => ResolveEpicId(card, lookup),
                TicketBoardSwimlaneKeys.NoEpic)
        };
    }

    private static IReadOnlyList<TicketSwimlaneBucket> GroupBy(
        IReadOnlyList<TicketSwimlaneCard> cards,
        Func<TicketSwimlaneCard, string> keyOf,
        Func<TicketSwimlaneCard, Guid?> entityOf,
        string? lastKey)
    {
        var groups = new Dictionary<string, (Guid? EntityId, List<Guid> TicketIds)>(StringComparer.Ordinal);
        foreach (var card in cards)
        {
            var key = keyOf(card);
            if (!groups.TryGetValue(key, out var group))
            {
                group = (entityOf(card), []);
                groups[key] = group;
            }

            group.TicketIds.Add(card.TicketId);
        }

        return groups
            .OrderBy(pair => lastKey != null && pair.Key == lastKey)
            .ThenBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => Bucket(pair.Key, pair.Value.EntityId, pair.Value.TicketIds))
            .ToList();
    }

    private static Guid? ResolveEpicId(TicketSwimlaneCard card, IReadOnlyDictionary<Guid, TicketSwimlaneCard> lookup)
    {
        var seen = new HashSet<Guid>();
        var current = card;
        while (seen.Add(current.TicketId))
        {
            if (current.Level == TicketIssueTypeLevel.Epic)
            {
                return current.TicketId;
            }

            if (current.ParentTicketId is not Guid parentId || !lookup.TryGetValue(parentId, out var parent))
            {
                return null;
            }

            current = parent;
            if (seen.Count >= TicketingConsts.MaxIssueHierarchyDepth)
            {
                return null;
            }
        }

        return null;
    }

    private static TicketSwimlaneBucket Bucket(string key, Guid? entityId, IReadOnlyList<Guid> ticketIds) =>
        new()
        {
            Key = key,
            EntityId = entityId,
            TicketIds = ticketIds
        };
}
