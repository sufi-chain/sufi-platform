using SufiChain.SufiPlatform.SufiWorks.Ticketing.Links;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;

public interface ITicketIssueLinkRepository : IRepository<TicketIssueLink, Guid>
{
    Task<List<TicketIssueLink>> GetListByTicketAsync(Guid ticketId, CancellationToken cancellationToken = default);

    Task<List<TicketIssueLink>> GetListBetweenAsync(
        Guid leftTicketId,
        Guid rightTicketId,
        CancellationToken cancellationToken = default);

    Task<Dictionary<Guid, int>> CountByTicketsAsync(
        IReadOnlyCollection<Guid> ticketIds,
        CancellationToken cancellationToken = default);
}
