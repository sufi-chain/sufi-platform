using SufiChain.SufiPlatform.HelpDesk.Ticketing.Links;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;

public interface ITicketIssueLinkTypeRepository : IRepository<TicketIssueLinkType, Guid>
{
    Task<TicketIssueLinkType?> FindByKeyAsync(string key, CancellationToken cancellationToken = default);

    Task<List<TicketIssueLinkType>> GetListOrderedAsync(CancellationToken cancellationToken = default);
}
