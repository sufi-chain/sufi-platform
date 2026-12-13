using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.CustomFields;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.MongoDB;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;

public class MongoTicketCustomFieldIndexRepository :
    MongoDbRepository<ITicketingMongoDbContext, TicketCustomFieldIndex, Guid>,
    ITicketCustomFieldIndexRepository
{
    public MongoTicketCustomFieldIndexRepository(IMongoDbContextProvider<ITicketingMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task ReplaceForTicketAsync(Guid ticketId, IReadOnlyList<TicketCustomFieldIndex> rows, CancellationToken cancellationToken = default)
    {
        var existing = await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .Where(item => item.TicketId == ticketId)
            .ToListAsync(GetCancellationToken(cancellationToken));
        if (existing.Count > 0)
        {
            await DeleteManyAsync(existing, autoSave: false, cancellationToken: GetCancellationToken(cancellationToken));
        }

        if (rows.Count > 0)
        {
            await InsertManyAsync(rows, autoSave: false, cancellationToken: GetCancellationToken(cancellationToken));
        }
    }

    public virtual async Task<List<TicketCustomFieldIndex>> GetListByTicketAsync(Guid ticketId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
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
        var query = (await GetQueryableAsync(GetCancellationToken(cancellationToken))).Where(item => item.FieldKey == fieldKey);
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
        var query = (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .Where(item => item.FieldKey == fieldKey && item.ValueOrdinal == 0);
        var ordered = kind switch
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
