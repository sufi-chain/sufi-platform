using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.CustomFields;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore.Repositories;

public class EfCoreTicketCustomFieldIndexRepository :
    EfCoreRepository<ITicketingDbContext, TicketCustomFieldIndex, Guid>,
    ITicketCustomFieldIndexRepository
{
    public EfCoreTicketCustomFieldIndexRepository(IDbContextProvider<ITicketingDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task ReplaceForTicketAsync(Guid ticketId, IReadOnlyList<TicketCustomFieldIndex> rows, CancellationToken cancellationToken = default)
    {
        var db = await GetDbContextAsync();
        var existing = await db.Set<TicketCustomFieldIndex>()
            .Where(item => item.TicketId == ticketId)
            .ToListAsync(GetCancellationToken(cancellationToken));
        if (existing.Count > 0)
        {
            db.RemoveRange(existing);
        }

        if (rows.Count > 0)
        {
            await db.AddRangeAsync(rows, GetCancellationToken(cancellationToken));
        }
    }

    public virtual async Task<List<TicketCustomFieldIndex>> GetListByTicketAsync(Guid ticketId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(item => item.TicketId == ticketId)
            .OrderBy(item => item.FieldKey)
            .ThenBy(item => item.ValueOrdinal)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<Guid>> FindTicketIdsAsync(
        string fieldKey,
        string? text,
        decimal? numeric,
        DateTime? date,
        Guid? guid,
        CancellationToken cancellationToken = default)
    {
        var query = (await GetQueryableAsync()).Where(item => item.FieldKey == fieldKey);
        if (!string.IsNullOrWhiteSpace(text))
        {
            query = query.Where(item => item.TextValue != null && item.TextValue.Contains(text));
        }

        if (numeric.HasValue)
        {
            query = query.Where(item => item.NumericValue == numeric.Value);
        }

        if (date.HasValue)
        {
            query = query.Where(item => item.DateValue == date.Value);
        }

        if (guid.HasValue)
        {
            query = query.Where(item => item.GuidValue == guid.Value);
        }

        return await query.Select(item => item.TicketId).Distinct().ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<Guid>> ListTicketIdsOrderedAsync(
        string fieldKey,
        TicketCustomFieldValueKind kind,
        bool descending,
        CancellationToken cancellationToken = default)
    {
        var query = (await GetQueryableAsync()).Where(item => item.FieldKey == fieldKey && item.ValueOrdinal == 0);
        IOrderedQueryable<TicketCustomFieldIndex> ordered = kind switch
        {
            TicketCustomFieldValueKind.Numeric => descending
                ? query.OrderByDescending(item => item.NumericValue)
                : query.OrderBy(item => item.NumericValue),
            TicketCustomFieldValueKind.Date => descending
                ? query.OrderByDescending(item => item.DateValue)
                : query.OrderBy(item => item.DateValue),
            TicketCustomFieldValueKind.Guid => descending
                ? query.OrderByDescending(item => item.GuidValue)
                : query.OrderBy(item => item.GuidValue),
            _ => descending
                ? query.OrderByDescending(item => item.TextValue)
                : query.OrderBy(item => item.TextValue)
        };

        return await ordered.Select(item => item.TicketId).ToListAsync(GetCancellationToken(cancellationToken));
    }
}
