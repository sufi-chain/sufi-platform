using System.Globalization;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;

public sealed class TicketJqlBindContext
{
    public Guid? CurrentUserId { get; init; }

    public DateTime UtcNow { get; init; } = DateTime.UtcNow;

    public IReadOnlyDictionary<string, IReadOnlyList<Guid>>? StatusIdsByName { get; init; }

    public IReadOnlyDictionary<string, IReadOnlyList<Guid>>? IssueTypeIdsByName { get; init; }

    public IReadOnlyCollection<Guid>? OpenSprintIds { get; init; }

    public IReadOnlyCollection<Guid>? ClosedSprintIds { get; init; }

    public IReadOnlyDictionary<string, IReadOnlyList<Guid>>? SprintIdsByName { get; init; }

    /// <summary>Ticket id to its parent. Present when the query names epic or parent.</summary>
    public IReadOnlyDictionary<Guid, Guid?>? ParentTicketIdByTicketId { get; init; }

    public IReadOnlyDictionary<string, IReadOnlyList<Guid>>? TicketIdsByNumber { get; init; }

    /// <summary>Link type catalog. Present when the query names issueLinkType.</summary>
    public IReadOnlyList<TicketJqlIssueLinkTypeName>? IssueLinkTypes { get; init; }

    /// <summary>Stored link rows. Present together with <see cref="IssueLinkTypes"/>.</summary>
    public IReadOnlyList<TicketJqlIssueLinkEdge>? IssueLinkEdges { get; init; }
}

public static class TicketJqlBinder
{
    public static TicketJqlParseResult Bind(TicketJqlParseResult parsed, TicketJqlBindContext context)
    {
        if (!parsed.Success)
        {
            return parsed;
        }

        var errors = new List<TicketJqlDiagnostic>();
        var filter = parsed.Filter == null ? null : BindNode(parsed.Filter, context, errors);
        var order = new List<TicketJqlSort>();
        foreach (var sort in parsed.Order)
        {
            if (sort.Field.IsCustom)
            {
                errors.Add(new TicketJqlDiagnostic(TicketJqlCodes.CustomFieldSort, sort.Position, sort.Field.Canonical));
                continue;
            }

            order.Add(sort);
        }

        return errors.Count > 0
            ? new TicketJqlParseResult(null, [], errors)
            : new TicketJqlParseResult(filter, order, []);
    }

    private static TicketJqlNode BindNode(TicketJqlNode node, TicketJqlBindContext context, List<TicketJqlDiagnostic> errors)
    {
        switch (node)
        {
            case TicketJqlAndNode and:
                return new TicketJqlAndNode(and.Terms.Select(term => BindNode(term, context, errors)).ToList());
            case TicketJqlOrNode or:
                return new TicketJqlOrNode(or.Terms.Select(term => BindNode(term, context, errors)).ToList());
            case TicketJqlNotNode not:
                return new TicketJqlNotNode(BindNode(not.Term, context, errors));
            case TicketJqlCompareNode compare:
                return BindCompare(compare, context, errors);
            default:
                return node;
        }
    }

    private static TicketJqlNode BindCompare(TicketJqlCompareNode compare, TicketJqlBindContext context, List<TicketJqlDiagnostic> errors)
    {
        if (compare.Field.IsCustom)
        {
            var customValues = new List<TicketJqlValue>();
            foreach (var value in compare.Values)
            {
                if (!TryResolveFunction(value, compare, context, errors, out var resolved))
                {
                    return compare;
                }

                customValues.AddRange(resolved);
            }

            return new TicketJqlCompareNode(compare.Field, compare.Operator, customValues, compare.Position);
        }

        var field = TicketJqlFieldCatalog.Find(compare.Field.Canonical);
        if (field == null || !field.Allows(compare.Operator))
        {
            errors.Add(new TicketJqlDiagnostic(
                TicketJqlCodes.TypeMismatch,
                compare.Position,
                TicketJqlFieldCatalog.OperatorText(compare.Operator),
                compare.Field.Canonical));
            return compare;
        }

        if (compare.Operator is TicketJqlOperator.IsEmpty or TicketJqlOperator.IsNotEmpty)
        {
            if (field.Name is "issueLinkType" or "linkedTicket" && context.IssueLinkEdges != null)
            {
                var membership = compare.Operator == TicketJqlOperator.IsEmpty
                    ? TicketJqlOperator.NotIn
                    : TicketJqlOperator.In;
                return IdMembership(compare, membership, TicketJqlIssueLinks.Endpoints(context.IssueLinkEdges));
            }

            return compare;
        }

        var values = new List<TicketJqlValue>();
        foreach (var value in compare.Values)
        {
            if (!TryResolveFunction(value, compare, context, errors, out var resolved))
            {
                continue;
            }

            foreach (var one in resolved)
            {
                if (!TryCoerce(field, compare.Operator, one, compare.Position, context, errors, out var coerced))
                {
                    continue;
                }

                values.AddRange(coerced);
            }
        }

        if (values.Count == 0)
        {
            if (errors.Count > 0)
            {
                return compare;
            }

            return compare.Operator is TicketJqlOperator.NotEqual or TicketJqlOperator.NotIn
                ? new TicketJqlConstantNode(true)
                : new TicketJqlConstantNode(false);
        }

        var op = compare.Operator;
        if (values.Count > 1 && op is TicketJqlOperator.Equal or TicketJqlOperator.NotEqual)
        {
            op = op == TicketJqlOperator.Equal ? TicketJqlOperator.In : TicketJqlOperator.NotIn;
        }

        if (field.Name == "epic" &&
            context.ParentTicketIdByTicketId != null &&
            op is not TicketJqlOperator.IsEmpty and not TicketJqlOperator.IsNotEmpty)
        {
            return RewriteEpic(compare, op, values, context.ParentTicketIdByTicketId);
        }

        if (field.Name == "linkedTicket" && context.IssueLinkEdges != null)
        {
            var membership = op is TicketJqlOperator.NotEqual or TicketJqlOperator.NotIn
                ? TicketJqlOperator.NotIn
                : TicketJqlOperator.In;
            return IdMembership(
                compare,
                membership,
                TicketJqlIssueLinks.Partners(
                    context.IssueLinkEdges,
                    values.Where(value => value.Guid.HasValue).Select(value => value.Guid!.Value)));
        }

        if (field.Name == "issueLinkType" && context.IssueLinkTypes != null && context.IssueLinkEdges != null)
        {
            var membership = op is TicketJqlOperator.NotEqual or TicketJqlOperator.NotIn
                ? TicketJqlOperator.NotIn
                : TicketJqlOperator.In;
            return IdMembership(
                compare,
                membership,
                TicketJqlIssueLinks.Tickets(context.IssueLinkTypes, context.IssueLinkEdges, values.Select(TextOf)));
        }

        return new TicketJqlCompareNode(compare.Field, op, values, compare.Position);
    }

    private static TicketJqlNode IdMembership(
        TicketJqlCompareNode compare,
        TicketJqlOperator membership,
        HashSet<Guid> ids)
    {
        if (ids.Count == 0)
        {
            return membership == TicketJqlOperator.NotIn
                ? new TicketJqlConstantNode(true)
                : new TicketJqlConstantNode(false);
        }

        return new TicketJqlCompareNode(
            TicketJqlFieldRef.FromRaw("id"),
            membership,
            ids.Select(TicketJqlValue.Id).ToList(),
            compare.Position);
    }

    private static TicketJqlNode RewriteEpic(
        TicketJqlCompareNode compare,
        TicketJqlOperator op,
        List<TicketJqlValue> values,
        IReadOnlyDictionary<Guid, Guid?> parents)
    {
        var seeds = values.Where(value => value.Guid.HasValue).Select(value => value.Guid!.Value).ToList();
        var members = TicketJqlEpics.Members(seeds, parents);
        if (members.Count == 0)
        {
            return op is TicketJqlOperator.NotEqual or TicketJqlOperator.NotIn
                ? new TicketJqlConstantNode(true)
                : new TicketJqlConstantNode(false);
        }

        var memberOp = op is TicketJqlOperator.NotEqual or TicketJqlOperator.NotIn
            ? TicketJqlOperator.NotIn
            : TicketJqlOperator.In;
        return new TicketJqlCompareNode(
            TicketJqlFieldRef.FromRaw("id"),
            memberOp,
            members.Select(TicketJqlValue.Id).ToList(),
            compare.Position);
    }

    private static bool TryResolveFunction(
        TicketJqlValue value,
        TicketJqlCompareNode compare,
        TicketJqlBindContext context,
        List<TicketJqlDiagnostic> errors,
        out List<TicketJqlValue> resolved)
    {
        resolved = [];
        if (value.Kind != TicketJqlValueKind.Function)
        {
            resolved.Add(value);
            return true;
        }

        var name = value.FunctionName ?? string.Empty;
        if (name.Equals("currentUser", StringComparison.OrdinalIgnoreCase))
        {
            if (context.CurrentUserId == null || context.CurrentUserId == Guid.Empty)
            {
                errors.Add(new TicketJqlDiagnostic(TicketJqlCodes.CurrentUserRequired, compare.Position));
                return false;
            }

            resolved.Add(TicketJqlValue.Id(context.CurrentUserId.Value));
            return true;
        }

        if (name.Equals("now", StringComparison.OrdinalIgnoreCase))
        {
            var utc = context.UtcNow.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(context.UtcNow, DateTimeKind.Utc)
                : context.UtcNow.ToUniversalTime();
            resolved.Add(TicketJqlValue.Date(utc));
            return true;
        }

        if (name.Equals("openSprints", StringComparison.OrdinalIgnoreCase) ||
            name.Equals("closedSprints", StringComparison.OrdinalIgnoreCase))
        {
            if (!string.Equals(compare.Field.Canonical, "sprint", StringComparison.OrdinalIgnoreCase))
            {
                errors.Add(new TicketJqlDiagnostic(
                    TicketJqlCodes.TypeMismatch,
                    compare.Position,
                    name + "()",
                    compare.Field.Canonical));
                return false;
            }

            var ids = name.Equals("openSprints", StringComparison.OrdinalIgnoreCase)
                ? context.OpenSprintIds
                : context.ClosedSprintIds;
            if (ids != null)
            {
                foreach (var id in ids)
                {
                    if (id != Guid.Empty)
                    {
                        resolved.Add(TicketJqlValue.Id(id));
                    }
                }
            }

            return true;
        }

        errors.Add(new TicketJqlDiagnostic(TicketJqlCodes.UnknownFunction, compare.Position, name));
        return false;
    }

    private static bool TryCoerce(
        TicketJqlField field,
        TicketJqlOperator op,
        TicketJqlValue value,
        int position,
        TicketJqlBindContext context,
        List<TicketJqlDiagnostic> errors,
        out List<TicketJqlValue> coerced)
    {
        coerced = [];
        switch (field.Domain)
        {
            case TicketJqlValueDomain.String:
                if (field.Name == "labels")
                {
                    if (TicketJqlLabels.Normalize(TextOf(value)).Length == 0)
                    {
                        errors.Add(new TicketJqlDiagnostic(TicketJqlCodes.UnknownValue, position, TextOf(value), field.Name));
                        return false;
                    }

                    coerced.Add(TicketJqlValue.String(TicketJqlLabels.Needle(TextOf(value), op == TicketJqlOperator.Contains)));
                    return true;
                }

                coerced.Add(TicketJqlValue.String(TextOf(value)));
                return true;
            case TicketJqlValueDomain.Number:
                return TryNumber(field, value, position, errors, coerced, duration: false);
            case TicketJqlValueDomain.Duration:
                return TryNumber(field, value, position, errors, coerced, duration: true);
            case TicketJqlValueDomain.IssueType:
                return TryNamedIds(value, position, context.IssueTypeIdsByName, field.Name, errors, coerced);
            case TicketJqlValueDomain.Guid:
                if (value.Kind == TicketJqlValueKind.Guid)
                {
                    coerced.Add(value);
                    return true;
                }

                if (Guid.TryParse(TextOf(value), out var id))
                {
                    coerced.Add(TicketJqlValue.Id(id));
                    return true;
                }

                if (field.Name is "parent" or "epic" or "linkedTicket" &&
                    TryNamedList(context.TicketIdsByNumber, TextOf(value), coerced))
                {
                    return true;
                }

                if (field.Name == "sprint" && TryNamedList(context.SprintIdsByName, TextOf(value), coerced))
                {
                    return true;
                }

                errors.Add(new TicketJqlDiagnostic(TicketJqlCodes.InvalidGuid, position, TextOf(value)));
                return false;
            case TicketJqlValueDomain.DateTime:
                if (value.Kind == TicketJqlValueKind.DateTime && value.Instant.HasValue)
                {
                    coerced.Add(value);
                    return true;
                }

                if (TryDate(TextOf(value), out var date))
                {
                    coerced.Add(TicketJqlValue.Date(date));
                    return true;
                }

                errors.Add(new TicketJqlDiagnostic(TicketJqlCodes.InvalidDate, position, TextOf(value)));
                return false;
            case TicketJqlValueDomain.Priority:
                return TryEnum(typeof(TicketPriority), field, value, position, errors, coerced);
            case TicketJqlValueDomain.Sla:
                return TryEnum(typeof(TicketSlaStatus), field, value, position, errors, coerced);
            case TicketJqlValueDomain.Channel:
                return TryEnum(typeof(TicketChannelOrigin), field, value, position, errors, coerced);
            case TicketJqlValueDomain.Status:
                return TryStatus(value, position, context, errors, coerced);
            case TicketJqlValueDomain.LinkType:
                var linkName = TextOf(value);
                if (!TicketJqlIssueLinks.Known(context.IssueLinkTypes, linkName))
                {
                    errors.Add(new TicketJqlDiagnostic(TicketJqlCodes.UnknownValue, position, linkName, field.Name));
                    return false;
                }

                coerced.Add(TicketJqlValue.String(linkName.Trim()));
                return true;
            default:
                errors.Add(new TicketJqlDiagnostic(TicketJqlCodes.TypeMismatch, position, field.Name, field.Name));
                return false;
        }
    }

    private static bool TryNumber(
        TicketJqlField field,
        TicketJqlValue value,
        int position,
        List<TicketJqlDiagnostic> errors,
        List<TicketJqlValue> coerced,
        bool duration)
    {
        decimal? parsed = value.Kind == TicketJqlValueKind.Number ? value.Number : null;
        if (parsed == null && duration && TicketJqlDurations.TryMinutes(TextOf(value), out var minutes))
        {
            parsed = minutes;
        }

        if (parsed == null && !duration &&
            decimal.TryParse(TextOf(value), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var number))
        {
            parsed = number;
        }

        if (parsed == null)
        {
            errors.Add(new TicketJqlDiagnostic(TicketJqlCodes.UnknownValue, position, TextOf(value), field.Name));
            return false;
        }

        if (duration)
        {
            if (!TicketJqlDurations.TryMinutes(parsed.Value.ToString(System.Globalization.CultureInfo.InvariantCulture), out var whole))
            {
                errors.Add(new TicketJqlDiagnostic(TicketJqlCodes.UnknownValue, position, TextOf(value), field.Name));
                return false;
            }

            coerced.Add(TicketJqlValue.Numeric(whole));
            return true;
        }

        coerced.Add(TicketJqlValue.Numeric(parsed.Value));
        return true;
    }

    private static bool TryNamedIds(
        TicketJqlValue value,
        int position,
        IReadOnlyDictionary<string, IReadOnlyList<Guid>>? idsByName,
        string fieldName,
        List<TicketJqlDiagnostic> errors,
        List<TicketJqlValue> coerced)
    {
        if (value.Kind == TicketJqlValueKind.Guid && value.Guid.HasValue)
        {
            coerced.Add(value);
            return true;
        }

        var text = TextOf(value);
        if (Guid.TryParse(text, out var id))
        {
            coerced.Add(TicketJqlValue.Id(id));
            return true;
        }

        if (idsByName != null && idsByName.TryGetValue(text, out var ids) && ids.Count > 0)
        {
            foreach (var named in ids)
            {
                coerced.Add(TicketJqlValue.Id(named));
            }

            return true;
        }

        errors.Add(new TicketJqlDiagnostic(TicketJqlCodes.UnknownValue, position, text, fieldName));
        return false;
    }

    private static bool TryNamedList(
        IReadOnlyDictionary<string, IReadOnlyList<Guid>>? idsByName,
        string text,
        List<TicketJqlValue> coerced)
    {
        if (idsByName == null || !idsByName.TryGetValue(text, out var ids) || ids.Count == 0)
        {
            return false;
        }

        foreach (var id in ids)
        {
            coerced.Add(TicketJqlValue.Id(id));
        }

        return true;
    }

    private static bool TryEnum(Type enumType, TicketJqlField field, TicketJqlValue value, int position, List<TicketJqlDiagnostic> errors, List<TicketJqlValue> coerced)
    {
        if (value.Kind == TicketJqlValueKind.Enum && value.EnumNumber.HasValue)
        {
            coerced.Add(value);
            return true;
        }

        var text = TextOf(value);
        if (Enum.TryParse(enumType, text, ignoreCase: true, out var parsed) && Enum.IsDefined(enumType, parsed))
        {
            coerced.Add(TicketJqlValue.Enum(Convert.ToInt32(parsed, CultureInfo.InvariantCulture), parsed.ToString()!));
            return true;
        }

        errors.Add(new TicketJqlDiagnostic(TicketJqlCodes.UnknownValue, position, text, field.Name));
        return false;
    }

    private static bool TryStatus(TicketJqlValue value, int position, TicketJqlBindContext context, List<TicketJqlDiagnostic> errors, List<TicketJqlValue> coerced)
    {
        if (value.Kind == TicketJqlValueKind.Guid && value.Guid.HasValue)
        {
            coerced.Add(value);
            return true;
        }

        var text = TextOf(value);
        if (Guid.TryParse(text, out var id))
        {
            coerced.Add(TicketJqlValue.Id(id));
            return true;
        }

        if (context.StatusIdsByName != null && context.StatusIdsByName.TryGetValue(text, out var ids) && ids.Count > 0)
        {
            foreach (var statusId in ids)
            {
                coerced.Add(TicketJqlValue.Id(statusId));
            }

            return true;
        }

        errors.Add(new TicketJqlDiagnostic(TicketJqlCodes.UnknownStatus, position, text));
        return false;
    }

    private static bool TryDate(string text, out DateTime utc)
    {
        if (DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out utc))
        {
            utc = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
            return true;
        }

        utc = default;
        return false;
    }

    private static string TextOf(TicketJqlValue value) => value.Kind switch
    {
        TicketJqlValueKind.String or TicketJqlValueKind.Word or TicketJqlValueKind.Enum => value.Text ?? string.Empty,
        TicketJqlValueKind.Number => value.Number?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
        TicketJqlValueKind.Guid => value.Guid?.ToString() ?? string.Empty,
        TicketJqlValueKind.DateTime => value.Instant?.ToString("o", CultureInfo.InvariantCulture) ?? string.Empty,
        _ => value.Display()
    };
}
