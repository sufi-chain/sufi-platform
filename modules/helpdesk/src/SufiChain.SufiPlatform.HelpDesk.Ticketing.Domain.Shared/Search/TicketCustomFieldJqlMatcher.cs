namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;

/// <summary>
/// One indexed custom-field value used by JQL. EF and Mongo load these rows from TicketCustomFieldIndex.
/// </summary>
public readonly record struct TicketCustomFieldJqlRow(
    Guid TicketId,
    string? Text,
    decimal? Number,
    DateTime? Date,
    Guid? Id);

/// <summary>
/// Decides which tickets match one custom-field atom. IS EMPTY is every ticket id that has no row for the field.
/// </summary>
public static class TicketCustomFieldJqlMatcher
{
    public static IReadOnlyCollection<Guid> Match(
        IReadOnlyList<TicketCustomFieldJqlRow> rows,
        IReadOnlyCollection<Guid> allTicketIds,
        TicketJqlOperator op,
        IReadOnlyList<TicketJqlValue> values)
    {
        var present = rows.Select(row => row.TicketId).ToHashSet();
        if (op == TicketJqlOperator.IsNotEmpty)
        {
            return present.ToList();
        }

        if (op == TicketJqlOperator.IsEmpty)
        {
            return allTicketIds.Where(id => !present.Contains(id)).ToList();
        }

        var byTicket = rows.GroupBy(row => row.TicketId);
        var matched = new List<Guid>();
        foreach (var ticket in byTicket)
        {
            var hits = ticket.ToList();
            var include = op is TicketJqlOperator.NotEqual or TicketJqlOperator.NotIn
                ? hits.Count > 0 && values.Count > 0 && hits.All(row => values.All(value => !Same(row, value)))
                : values.Any(value => hits.Any(row => Satisfies(row, op, value)));
            if (include)
            {
                matched.Add(ticket.Key);
            }
        }

        return matched;
    }

    private static bool Satisfies(TicketCustomFieldJqlRow row, TicketJqlOperator op, TicketJqlValue value)
    {
        return value.Kind switch
        {
            TicketJqlValueKind.Number => Ordered(row.Number, value.Number, op),
            TicketJqlValueKind.DateTime => Ordered(row.Date, value.Instant, op),
            TicketJqlValueKind.Guid => op is TicketJqlOperator.Equal or TicketJqlOperator.In && row.Id == value.Guid,
            _ => Text(row.Text, value.Text, op)
        };
    }

    private static bool Same(TicketCustomFieldJqlRow row, TicketJqlValue value) =>
        Satisfies(row, TicketJqlOperator.Equal, value);

    private static bool Ordered<T>(T? left, T? right, TicketJqlOperator op)
        where T : struct, IComparable<T>
    {
        if (left is null || right is null)
        {
            return false;
        }

        var compare = left.Value.CompareTo(right.Value);
        return op switch
        {
            TicketJqlOperator.Equal or TicketJqlOperator.In => compare == 0,
            TicketJqlOperator.GreaterThan => compare > 0,
            TicketJqlOperator.GreaterThanOrEqual => compare >= 0,
            TicketJqlOperator.LessThan => compare < 0,
            TicketJqlOperator.LessThanOrEqual => compare <= 0,
            _ => false
        };
    }

    private static bool Text(string? left, string? right, TicketJqlOperator op)
    {
        if (string.IsNullOrEmpty(left) || right == null)
        {
            return false;
        }

        return op switch
        {
            TicketJqlOperator.Equal or TicketJqlOperator.In => string.Equals(left, right, StringComparison.Ordinal),
            TicketJqlOperator.Contains => left.Contains(right, StringComparison.Ordinal),
            TicketJqlOperator.GreaterThan => string.Compare(left, right, StringComparison.Ordinal) > 0,
            TicketJqlOperator.GreaterThanOrEqual => string.Compare(left, right, StringComparison.Ordinal) >= 0,
            TicketJqlOperator.LessThan => string.Compare(left, right, StringComparison.Ordinal) < 0,
            TicketJqlOperator.LessThanOrEqual => string.Compare(left, right, StringComparison.Ordinal) <= 0,
            _ => false
        };
    }
}
