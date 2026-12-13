using SufiChain.SufiPlatform.HelpDesk.Ticketing.CustomFields;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;

public interface ITicketCustomFieldIndexRepository : IRepository<TicketCustomFieldIndex, Guid>
{
    Task ReplaceForTicketAsync(Guid ticketId, IReadOnlyList<TicketCustomFieldIndex> rows, CancellationToken cancellationToken = default);

    Task<List<TicketCustomFieldIndex>> GetListByTicketAsync(Guid ticketId, CancellationToken cancellationToken = default);

    Task<List<Guid>> FindTicketIdsAsync(
        string fieldKey,
        string? text,
        decimal? numeric,
        DateTime? date,
        Guid? guid,
        CancellationToken cancellationToken = default);

    Task<List<Guid>> ListTicketIdsOrderedAsync(
        string fieldKey,
        TicketCustomFieldValueKind kind,
        bool descending,
        CancellationToken cancellationToken = default);
}
