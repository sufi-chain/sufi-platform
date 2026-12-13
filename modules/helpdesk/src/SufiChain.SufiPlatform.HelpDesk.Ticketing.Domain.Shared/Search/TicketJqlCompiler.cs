namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;

/// <summary>
/// One custom-field atom after functions such as currentUser() are resolved.
/// The EF and Mongo modules register an implementation over TicketCustomFieldIndex.
/// A query that names a custom field fails with a diagnostic when that implementation is absent.
/// An implementation returns the ticket ids for which this predicate is true.
/// IS EMPTY means tickets that have no stored value for <see cref="FieldKey"/>.
/// </summary>
public sealed class TicketJqlCustomFieldPredicate
{
    public TicketJqlCustomFieldPredicate(string fieldKey, TicketJqlOperator op, IReadOnlyList<TicketJqlValue> values)
    {
        FieldKey = fieldKey;
        Operator = op;
        Values = values;
    }

    public string FieldKey { get; }

    public TicketJqlOperator Operator { get; }

    public IReadOnlyList<TicketJqlValue> Values { get; }
}

/// <summary>
/// Extension point for JQL over ticket custom fields. The EF and Mongo modules register
/// an implementation backed by TicketCustomFieldIndex. Each predicate is matched on its own; AND, OR and NOT
/// stay in the ticket query after the predicate is replaced with <c>id IN (matched ids)</c>.
/// </summary>
public interface ITicketJqlCustomFieldIndex
{
    bool IsAvailable { get; }

    Task<IReadOnlyCollection<Guid>> MatchAsync(TicketJqlCustomFieldPredicate predicate, CancellationToken cancellationToken = default);
}

public sealed class TicketJqlCompilation
{
    public TicketJqlCompilation(TicketJqlNode? filter, IReadOnlyList<TicketJqlSort> order, IReadOnlyList<TicketJqlDiagnostic> errors)
    {
        Filter = filter;
        Order = order;
        Errors = errors;
    }

    public TicketJqlNode? Filter { get; }

    public IReadOnlyList<TicketJqlSort> Order { get; }

    public IReadOnlyList<TicketJqlDiagnostic> Errors { get; }

    public bool Success => Errors.Count == 0;
}

public static class TicketJqlCompiler
{
    public static async Task<TicketJqlCompilation> CompileAsync(
        string? query,
        TicketJqlBindContext context,
        ITicketJqlCustomFieldIndex? customFields,
        CancellationToken cancellationToken = default)
    {
        var parsed = TicketJqlParser.Parse(query);
        var bound = TicketJqlBinder.Bind(parsed, context);
        if (!bound.Success)
        {
            return new TicketJqlCompilation(null, [], bound.Errors);
        }

        var errors = new List<TicketJqlDiagnostic>();
        var filter = bound.Filter == null
            ? null
            : await RewriteAsync(bound.Filter, customFields, errors, cancellationToken);
        if (errors.Count > 0)
        {
            return new TicketJqlCompilation(null, [], errors);
        }

        return new TicketJqlCompilation(filter, bound.Order, []);
    }

    private static async Task<TicketJqlNode> RewriteAsync(
        TicketJqlNode node,
        ITicketJqlCustomFieldIndex? customFields,
        List<TicketJqlDiagnostic> errors,
        CancellationToken cancellationToken)
    {
        switch (node)
        {
            case TicketJqlAndNode and:
            {
                var terms = new List<TicketJqlNode>();
                foreach (var term in and.Terms)
                {
                    terms.Add(await RewriteAsync(term, customFields, errors, cancellationToken));
                }

                return new TicketJqlAndNode(terms);
            }
            case TicketJqlOrNode or:
            {
                var terms = new List<TicketJqlNode>();
                foreach (var term in or.Terms)
                {
                    terms.Add(await RewriteAsync(term, customFields, errors, cancellationToken));
                }

                return new TicketJqlOrNode(terms);
            }
            case TicketJqlNotNode not:
                return new TicketJqlNotNode(await RewriteAsync(not.Term, customFields, errors, cancellationToken));
            case TicketJqlCompareNode compare when compare.Field.IsCustom:
                return await RewriteCustomAsync(compare, customFields, errors, cancellationToken);
            default:
                return node;
        }
    }

    private static async Task<TicketJqlNode> RewriteCustomAsync(
        TicketJqlCompareNode compare,
        ITicketJqlCustomFieldIndex? customFields,
        List<TicketJqlDiagnostic> errors,
        CancellationToken cancellationToken)
    {
        if (customFields == null || !customFields.IsAvailable)
        {
            errors.Add(new TicketJqlDiagnostic(TicketJqlCodes.CustomFieldIndexMissing, compare.Position, compare.Field.Canonical));
            return new TicketJqlConstantNode(false);
        }

        var ids = await customFields.MatchAsync(
            new TicketJqlCustomFieldPredicate(compare.Field.Canonical, compare.Operator, compare.Values),
            cancellationToken);
        if (ids.Count == 0)
        {
            return new TicketJqlConstantNode(false);
        }

        var values = ids.Select(TicketJqlValue.Id).ToList();
        return new TicketJqlCompareNode(TicketJqlFieldRef.FromRaw("id"), TicketJqlOperator.In, values, compare.Position);
    }
}
