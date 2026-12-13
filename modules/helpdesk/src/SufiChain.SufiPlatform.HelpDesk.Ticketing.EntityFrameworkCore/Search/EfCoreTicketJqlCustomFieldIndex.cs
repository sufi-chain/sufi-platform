using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore.Search;

/// <summary>
/// JQL custom-field atoms against TicketCustomFieldIndex on SQL Server.
/// </summary>
public class EfCoreTicketJqlCustomFieldIndex : ITicketJqlCustomFieldIndex
{
    private readonly ITicketCustomFieldIndexRepository _indexes;
    private readonly ITicketRepository _tickets;

    public EfCoreTicketJqlCustomFieldIndex(
        ITicketCustomFieldIndexRepository indexes,
        ITicketRepository tickets)
    {
        _indexes = indexes;
        _tickets = tickets;
    }

    public bool IsAvailable => true;

    public virtual async Task<IReadOnlyCollection<Guid>> MatchAsync(
        TicketJqlCustomFieldPredicate predicate,
        CancellationToken cancellationToken = default)
    {
        var stored = await (await _indexes.GetQueryableAsync())
            .Where(row => row.FieldKey == predicate.FieldKey)
            .ToListAsync(cancellationToken);
        var rows = stored
            .Select(row => new TicketCustomFieldJqlRow(row.TicketId, row.TextValue, row.NumericValue, row.DateValue, row.GuidValue))
            .ToList();
        IReadOnlyCollection<Guid> allTicketIds = [];
        if (predicate.Operator == TicketJqlOperator.IsEmpty)
        {
            allTicketIds = await (await _tickets.GetQueryableAsync())
                .Select(ticket => ticket.Id)
                .ToListAsync(cancellationToken);
        }

        return TicketCustomFieldJqlMatcher.Match(rows, allTicketIds, predicate.Operator, predicate.Values);
    }
}
