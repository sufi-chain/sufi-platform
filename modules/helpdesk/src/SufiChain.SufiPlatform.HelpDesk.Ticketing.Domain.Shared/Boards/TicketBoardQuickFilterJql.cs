using System.Globalization;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

/// <summary>
/// Names the board already loaded for its quick-filter lists. A name that belongs to more than one
/// id is not used, so a saved clause stays in the query instead of picking the wrong chip.
/// </summary>
public sealed class TicketBoardQuickFilterVocabulary
{
    public Dictionary<Guid, string> Labels { get; init; } = [];

    public Dictionary<Guid, string> IssueTypes { get; init; } = [];

    public Dictionary<Guid, string> Statuses { get; init; } = [];

    public Guid? FindLabel(string? text) => Find(Labels, text, TicketJqlLabels.Normalize);

    public Guid? FindIssueType(string? text) => Find(IssueTypes, text, value => value.Trim());

    public Guid? FindStatus(string? text) => Find(Statuses, text, value => value.Trim());

    public string? UniqueLabel(Guid id) => Unique(Labels, id, TicketJqlLabels.Normalize);

    public string? UniqueIssueType(Guid id) => Unique(IssueTypes, id, value => value.Trim());

    public string? UniqueStatus(Guid id) => Unique(Statuses, id, value => value.Trim());

    private static Guid? Find(Dictionary<Guid, string> names, string? text, Func<string, string> key)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        if (Guid.TryParse(text, out var id) && names.ContainsKey(id))
        {
            return id;
        }

        var wanted = key(text);
        if (wanted.Length == 0)
        {
            return null;
        }

        Guid? found = null;
        foreach (var pair in names)
        {
            if (!string.Equals(key(pair.Value), wanted, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (found.HasValue)
            {
                return null;
            }

            found = pair.Key;
        }

        return found;
    }

    private static string? Unique(Dictionary<Guid, string> names, Guid id, Func<string, string> key)
    {
        if (!names.TryGetValue(id, out var name) || string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var wanted = key(name);
        var count = 0;
        foreach (var value in names.Values)
        {
            if (string.Equals(key(value), wanted, StringComparison.OrdinalIgnoreCase))
            {
                count++;
            }
        }

        return count == 1 ? name.Trim() : null;
    }
}

/// <summary>
/// Turns quick-filter chips into JQL and reads those clauses back. A clause this class does not
/// understand, including OR and ORDER BY, stays in the saved query.
/// </summary>
public static class TicketBoardQuickFilterJql
{
    public static string? Write(TicketBoardQuickFilter filter, TicketBoardQuickFilterVocabulary vocabulary, DateTime utcNow)
    {
        var clauses = new List<string>();
        if (filter.MyIssues)
        {
            clauses.Add("assignee = currentUser()");
        }
        else if (filter.UnassignedOnly)
        {
            clauses.Add("assignee IS EMPTY");
        }
        else if (filter.AssigneeId is Guid assignee)
        {
            clauses.Add("assignee = " + Quote(assignee.ToString("D")));
        }

        if (filter.LabelId is Guid labelId && vocabulary.UniqueLabel(labelId) is string label)
        {
            clauses.Add("labels = " + Quote(label));
        }

        if (filter.IssueTypeId is Guid issueTypeId)
        {
            var issueType = vocabulary.UniqueIssueType(issueTypeId) ?? issueTypeId.ToString("D");
            clauses.Add("issueType = " + Quote(issueType));
        }

        if (filter.EpicId is Guid epicId)
        {
            clauses.Add("epic = " + Quote(epicId.ToString("D")));
        }

        if (filter.Priority is TicketPriority priority)
        {
            clauses.Add("priority = " + priority);
        }

        if (filter.DueSoon)
        {
            var day = ToUtc(utcNow).Date.AddDays(TicketBoardQuickFilter.DueSoonDays);
            clauses.Add("due <= " + Quote(day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
        }

        if (filter.StatusIds.Count > 0)
        {
            var values = filter.StatusIds
                .Distinct()
                .OrderBy(id => id)
                .Select(id => Quote(vocabulary.UniqueStatus(id) ?? id.ToString("D")));
            clauses.Add("status IN (" + string.Join(", ", values) + ")");
        }

        return clauses.Count == 0 ? null : string.Join(" AND ", clauses);
    }

    public static TicketBoardQuickFilter Read(string? query, TicketBoardQuickFilterVocabulary vocabulary, DateTime utcNow)
    {
        var filter = new TicketBoardQuickFilter();
        if (!TryTerms(query, out var terms, out _, out _))
        {
            return filter;
        }

        foreach (var term in Consumed(terms, vocabulary, utcNow))
        {
            Apply(filter, term, vocabulary, utcNow);
        }

        return filter;
    }

    public static string? Merge(string? existing, TicketBoardQuickFilter filter, TicketBoardQuickFilterVocabulary vocabulary, DateTime utcNow)
    {
        var chips = Write(filter, vocabulary, utcNow);
        if (!TryTerms(existing, out var terms, out var order, out var opaque))
        {
            return string.IsNullOrWhiteSpace(chips) ? Normalize(existing) : chips;
        }

        if (opaque)
        {
            var whole = Join(Rebuild(ParsedFilter(existing), existing), order);
            return Combine(chips, whole ?? Normalize(existing));
        }

        var consumed = Consumed(terms, vocabulary, utcNow).ToHashSet();
        var leftover = terms.Where(term => !consumed.Contains(term)).Select(Clause).ToList();
        return Combine(chips, Join(leftover.Count == 0 ? null : string.Join(" AND ", leftover), order));
    }

    private static string? Combine(string? chips, string? preserved)
    {
        if (string.IsNullOrWhiteSpace(chips))
        {
            return string.IsNullOrWhiteSpace(preserved) ? null : preserved;
        }

        if (string.IsNullOrWhiteSpace(preserved))
        {
            return chips;
        }

        if (preserved.StartsWith("ORDER BY ", StringComparison.Ordinal))
        {
            return chips + " " + preserved;
        }

        return chips + " AND " + preserved;
    }

    private static bool TryTerms(
        string? query,
        out List<TicketJqlCompareNode> terms,
        out IReadOnlyList<TicketJqlSort> order,
        out bool opaque)
    {
        terms = [];
        order = [];
        opaque = false;
        if (string.IsNullOrWhiteSpace(query))
        {
            return true;
        }

        var parsed = TicketJqlParser.Parse(query);
        if (parsed.Errors.Count > 0)
        {
            return false;
        }

        order = parsed.Order;
        if (parsed.Filter == null)
        {
            return true;
        }

        if (!Flatten(parsed.Filter, terms))
        {
            opaque = true;
            terms.Clear();
        }

        return true;
    }

    private static bool Flatten(TicketJqlNode node, List<TicketJqlCompareNode> terms)
    {
        switch (node)
        {
            case TicketJqlCompareNode compare:
                terms.Add(compare);
                return true;
            case TicketJqlAndNode and:
                foreach (var term in and.Terms)
                {
                    if (!Flatten(term, terms))
                    {
                        return false;
                    }
                }

                return true;
            default:
                return false;
        }
    }

    private static List<TicketJqlCompareNode> Consumed(
        List<TicketJqlCompareNode> terms,
        TicketBoardQuickFilterVocabulary vocabulary,
        DateTime utcNow)
    {
        var consumed = new List<TicketJqlCompareNode>();
        foreach (var group in terms.GroupBy(term => term.Field.Canonical, StringComparer.OrdinalIgnoreCase))
        {
            var matches = group.Where(term => Recognized(term, vocabulary, utcNow)).ToList();
            if (matches.Count == 1 && group.Count() == 1)
            {
                consumed.Add(matches[0]);
            }
        }

        return consumed;
    }

    private static bool Recognized(TicketJqlCompareNode term, TicketBoardQuickFilterVocabulary vocabulary, DateTime utcNow)
    {
        var values = term.Values;
        switch (term.Field.Canonical)
        {
            case "assignee":
                return term.Operator == TicketJqlOperator.IsEmpty
                    || (term.Operator == TicketJqlOperator.Equal && values.Count == 1 && (IsCurrentUser(values[0]) || GuidOf(values[0]).HasValue));
            case "labels":
                return term.Operator == TicketJqlOperator.Equal && values.Count == 1 && vocabulary.FindLabel(Text(values[0])).HasValue;
            case "issueType":
                return term.Operator == TicketJqlOperator.Equal && values.Count == 1 && (GuidOf(values[0]).HasValue || vocabulary.FindIssueType(Text(values[0])).HasValue);
            case "epic":
                return term.Operator == TicketJqlOperator.Equal && values.Count == 1 && GuidOf(values[0]).HasValue;
            case "priority":
                return term.Operator == TicketJqlOperator.Equal && values.Count == 1 && Enum.TryParse<TicketPriority>(Text(values[0]), true, out _);
            case "due":
                return IsDueSoon(term, utcNow);
            case "status":
                return StatusIds(term, vocabulary) != null;
            default:
                return false;
        }
    }

    private static void Apply(TicketBoardQuickFilter filter, TicketJqlCompareNode term, TicketBoardQuickFilterVocabulary vocabulary, DateTime utcNow)
    {
        switch (term.Field.Canonical)
        {
            case "assignee" when term.Operator == TicketJqlOperator.IsEmpty:
                filter.UnassignedOnly = true;
                filter.MyIssues = false;
                filter.AssigneeId = null;
                break;
            case "assignee" when IsCurrentUser(term.Values[0]):
                filter.MyIssues = true;
                filter.UnassignedOnly = false;
                filter.AssigneeId = null;
                break;
            case "assignee" when GuidOf(term.Values[0]) is Guid assignee:
                filter.MyIssues = false;
                filter.UnassignedOnly = false;
                filter.AssigneeId = assignee;
                break;
            case "labels" when vocabulary.FindLabel(Text(term.Values[0])) is Guid label:
                filter.LabelId = label;
                break;
            case "issueType" when GuidOf(term.Values[0]) is Guid issueType:
                filter.IssueTypeId = issueType;
                break;
            case "issueType" when vocabulary.FindIssueType(Text(term.Values[0])) is Guid namedType:
                filter.IssueTypeId = namedType;
                break;
            case "epic" when GuidOf(term.Values[0]) is Guid epic:
                filter.EpicId = epic;
                break;
            case "priority" when Enum.TryParse<TicketPriority>(Text(term.Values[0]), true, out var priority):
                filter.Priority = priority;
                break;
            case "due" when IsDueSoon(term, utcNow):
                filter.DueSoon = true;
                break;
            case "status" when StatusIds(term, vocabulary) is List<Guid> statuses:
                filter.StatusIds = statuses;
                break;
        }
    }

    private static bool IsDueSoon(TicketJqlCompareNode term, DateTime utcNow)
    {
        if (term.Operator != TicketJqlOperator.LessThanOrEqual || term.Values.Count != 1 || !TryDate(Text(term.Values[0]), out var instant))
        {
            return false;
        }

        var day = instant.Date;
        var start = ToUtc(utcNow).Date;
        return day >= start && day <= start.AddDays(TicketBoardQuickFilter.DueSoonDays);
    }

    private static List<Guid>? StatusIds(TicketJqlCompareNode term, TicketBoardQuickFilterVocabulary vocabulary)
    {
        if (term.Operator is not (TicketJqlOperator.Equal or TicketJqlOperator.In) || term.Values.Count == 0)
        {
            return null;
        }

        var ids = new List<Guid>();
        foreach (var value in term.Values)
        {
            if (GuidOf(value) is Guid id)
            {
                ids.Add(id);
                continue;
            }

            if (vocabulary.FindStatus(Text(value)) is Guid named)
            {
                ids.Add(named);
                continue;
            }

            return null;
        }

        return ids;
    }

    private static string? Join(string? filter, IReadOnlyList<TicketJqlSort> order)
    {
        var sort = order.Count == 0
            ? null
            : "ORDER BY " + string.Join(", ", order.Select(item => item.Field.Raw + (item.Descending ? " DESC" : " ASC")));
        return Combine(filter, sort);
    }

    private static string? Rebuild(TicketJqlNode? node, string? original)
    {
        if (node == null)
        {
            return null;
        }

        return node switch
        {
            TicketJqlCompareNode compare => Clause(compare),
            TicketJqlAndNode and => string.Join(" AND ", and.Terms.Select(term => Rebuild(term, original))),
            TicketJqlOrNode or => "(" + string.Join(" OR ", or.Terms.Select(term => Rebuild(term, original))) + ")",
            TicketJqlNotNode not => "NOT " + Rebuild(not.Term, original),
            _ => Normalize(original)
        };
    }

    private static TicketJqlNode? ParsedFilter(string? query) =>
        string.IsNullOrWhiteSpace(query) ? null : TicketJqlParser.Parse(query).Filter;

    private static string Clause(TicketJqlCompareNode node)
    {
        var field = node.Field.Raw;
        return node.Operator switch
        {
            TicketJqlOperator.IsEmpty => field + " IS EMPTY",
            TicketJqlOperator.IsNotEmpty => field + " IS NOT EMPTY",
            TicketJqlOperator.In => field + " IN (" + string.Join(", ", node.Values.Select(ValueText)) + ")",
            TicketJqlOperator.NotIn => field + " NOT IN (" + string.Join(", ", node.Values.Select(ValueText)) + ")",
            _ => field + " " + TicketJqlFieldCatalog.OperatorText(node.Operator) + " " + ValueText(node.Values[0])
        };
    }

    private static string ValueText(TicketJqlValue value)
    {
        if (value.Kind == TicketJqlValueKind.Function)
        {
            return (value.FunctionName ?? string.Empty) + "()";
        }

        if (value.Kind == TicketJqlValueKind.Number)
        {
            return value.Number?.ToString(CultureInfo.InvariantCulture) ?? "0";
        }

        var text = Text(value);
        return value.Kind == TicketJqlValueKind.String || text.Any(char.IsWhiteSpace) ? Quote(text) : text;
    }

    private static string Text(TicketJqlValue value) => value.Kind switch
    {
        TicketJqlValueKind.String => value.Text ?? string.Empty,
        TicketJqlValueKind.Word => value.Text ?? string.Empty,
        TicketJqlValueKind.Function => value.FunctionName ?? string.Empty,
        _ => value.Display()
    };

    private static bool IsCurrentUser(TicketJqlValue value) =>
        value.Kind == TicketJqlValueKind.Function &&
        string.Equals(value.FunctionName, "currentUser", StringComparison.OrdinalIgnoreCase);

    private static Guid? GuidOf(TicketJqlValue value)
    {
        if (value.Kind == TicketJqlValueKind.Guid && value.Guid.HasValue)
        {
            return value.Guid;
        }

        return Guid.TryParse(Text(value), out var id) ? id : null;
    }

    private static bool TryDate(string text, out DateTime utc) =>
        DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out utc);

    private static DateTime ToUtc(DateTime value) =>
        value.Kind == DateTimeKind.Utc ? value : value.ToUniversalTime();

    private static string Quote(string text) => "\"" + text.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";

    private static string? Normalize(string? query) => string.IsNullOrWhiteSpace(query) ? null : query.Trim();
}
