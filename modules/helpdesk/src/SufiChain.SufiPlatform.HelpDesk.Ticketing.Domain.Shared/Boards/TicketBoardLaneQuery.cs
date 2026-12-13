using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

/// <summary>
/// Quick filters for one board. Saving them writes the same constraints into the board's
/// JQL query. The query is still combined with these filters when the columns load.
/// </summary>
public sealed class TicketBoardQuickFilter
{
    public const int DueSoonDays = 7;

    public bool MyIssues { get; set; }

    public Guid? AssigneeId { get; set; }

    public bool UnassignedOnly { get; set; }

    public Guid? LabelId { get; set; }

    public Guid? IssueTypeId { get; set; }

    public Guid? EpicId { get; set; }

    public TicketPriority? Priority { get; set; }

    public bool DueSoon { get; set; }

    public List<Guid> StatusIds { get; set; } = [];

    public bool HasAny =>
        MyIssues
        || UnassignedOnly
        || AssigneeId.HasValue
        || LabelId.HasValue
        || IssueTypeId.HasValue
        || EpicId.HasValue
        || Priority.HasValue
        || DueSoon
        || StatusIds.Count > 0;

    public void Clear()
    {
        CopyFrom(new TicketBoardQuickFilter());
    }

    public void CopyFrom(TicketBoardQuickFilter source)
    {
        MyIssues = source.MyIssues;
        AssigneeId = source.AssigneeId;
        UnassignedOnly = source.UnassignedOnly;
        LabelId = source.LabelId;
        IssueTypeId = source.IssueTypeId;
        EpicId = source.EpicId;
        Priority = source.Priority;
        DueSoon = source.DueSoon;
        StatusIds = source.StatusIds.ToList();
    }

    public bool IncludesColumn(Guid statusId) => StatusIds.Count == 0 || StatusIds.Contains(statusId);

    public static string? NormalizeQuery(string? query) =>
        string.IsNullOrWhiteSpace(query) ? null : query.Trim();

    public TicketBoardLaneCriteria Compose(
        Guid columnStatusId,
        string? keyword,
        string? savedQuery,
        Guid? currentUserId,
        DateTime utcNow,
        IReadOnlyCollection<Guid>? labelTicketIds,
        IReadOnlyCollection<Guid>? epicTicketIds)
    {
        var query = NormalizeQuery(savedQuery);
        if (!IncludesColumn(columnStatusId))
        {
            return TicketBoardLaneCriteria.Skip(query);
        }

        Guid? assignee = null;
        var unassigned = false;
        if (MyIssues)
        {
            if (currentUserId is not Guid user || user == Guid.Empty)
            {
                return TicketBoardLaneCriteria.None(query);
            }

            assignee = user;
        }
        else if (UnassignedOnly)
        {
            unassigned = true;
        }
        else if (AssigneeId == Guid.Empty)
        {
            return TicketBoardLaneCriteria.None(query);
        }
        else
        {
            assignee = AssigneeId;
        }

        IReadOnlyCollection<Guid>? ticketIds = null;
        if (LabelId.HasValue)
        {
            ticketIds = labelTicketIds ?? [];
        }

        if (EpicId.HasValue)
        {
            ticketIds = Intersect(ticketIds, epicTicketIds ?? []);
        }

        if (ticketIds is { Count: 0 })
        {
            return TicketBoardLaneCriteria.None(query);
        }

        return new TicketBoardLaneCriteria
        {
            SavedQuery = query,
            WorkflowStatusIds = [columnStatusId],
            AssigneeId = assignee,
            UnassignedOnly = unassigned,
            IssueTypeId = IssueTypeId,
            Priority = Priority,
            Keyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim(),
            DueOnOrBefore = DueSoon ? utcNow.AddDays(DueSoonDays) : null,
            TicketIds = ticketIds
        };
    }

    public static IReadOnlyCollection<Guid>? Intersect(
        IReadOnlyCollection<Guid>? left,
        IReadOnlyCollection<Guid>? right)
    {
        if (left == null)
        {
            return right;
        }

        if (right == null)
        {
            return left;
        }

        var ids = new HashSet<Guid>(left);
        ids.IntersectWith(right);
        return ids.ToList();
    }
}

public sealed class TicketBoardLaneCriteria
{
    public bool SkipColumn { get; init; }

    public bool Empty { get; init; }

    public string? SavedQuery { get; init; }

    public Guid[] WorkflowStatusIds { get; init; } = [];

    public Guid? AssigneeId { get; init; }

    public bool UnassignedOnly { get; init; }

    public Guid? IssueTypeId { get; init; }

    public TicketPriority? Priority { get; init; }

    public string? Keyword { get; init; }

    public DateTime? DueOnOrBefore { get; init; }

    public IReadOnlyCollection<Guid>? TicketIds { get; init; }

    public static TicketBoardLaneCriteria Skip(string? savedQuery) => new()
    {
        SkipColumn = true,
        SavedQuery = savedQuery
    };

    public static TicketBoardLaneCriteria None(string? savedQuery) => new()
    {
        Empty = true,
        SavedQuery = savedQuery
    };
}

public sealed class TicketHierarchyRow
{
    public Guid Id { get; set; }

    public Guid? ParentTicketId { get; set; }

    public Guid? IssueTypeId { get; set; }

    public string Subject { get; set; } = string.Empty;

    public string Number { get; set; } = string.Empty;

    public TicketPriority Priority { get; set; }

    public Guid? AssigneeId { get; set; }
}

public static class TicketBoardEpicMembership
{
    public static IReadOnlyList<Guid> TicketIdsInEpic(Guid epicId, IReadOnlyList<TicketHierarchyRow> rows)
    {
        if (rows.All(row => row.Id != epicId))
        {
            return [];
        }

        var children = new Dictionary<Guid, List<Guid>>();
        foreach (var row in rows)
        {
            if (row.ParentTicketId is not Guid parent)
            {
                continue;
            }

            if (!children.TryGetValue(parent, out var list))
            {
                list = [];
                children[parent] = list;
            }

            list.Add(row.Id);
        }

        var ids = new List<Guid>();
        var seen = new HashSet<Guid>();
        var queue = new Queue<(Guid Id, int Depth)>();
        queue.Enqueue((epicId, 0));
        while (queue.Count > 0)
        {
            var (id, depth) = queue.Dequeue();
            if (!seen.Add(id) || depth > TicketingConsts.MaxIssueHierarchyDepth)
            {
                continue;
            }

            ids.Add(id);
            if (depth == TicketingConsts.MaxIssueHierarchyDepth || !children.TryGetValue(id, out var next))
            {
                continue;
            }

            foreach (var child in next)
            {
                queue.Enqueue((child, depth + 1));
            }
        }

        return ids;
    }

    public static List<TicketHierarchyRow> AncestorsMissingFrom(
        IReadOnlyCollection<Guid> loadedIds,
        IReadOnlyList<TicketHierarchyRow> rows)
    {
        var byId = new Dictionary<Guid, TicketHierarchyRow>();
        foreach (var row in rows)
        {
            byId[row.Id] = row;
        }

        var loaded = loadedIds.ToHashSet();
        var extra = new Dictionary<Guid, TicketHierarchyRow>();
        foreach (var id in loadedIds)
        {
            if (!byId.TryGetValue(id, out var current))
            {
                continue;
            }

            var seen = new HashSet<Guid> { id };
            var depth = 0;
            while (current.ParentTicketId is Guid parent
                   && seen.Add(parent)
                   && depth < TicketingConsts.MaxIssueHierarchyDepth
                   && byId.TryGetValue(parent, out var parentRow))
            {
                if (!loaded.Contains(parent))
                {
                    extra[parent] = parentRow;
                }

                current = parentRow;
                depth++;
            }
        }

        return extra.Values.ToList();
    }
}
