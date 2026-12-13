using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;

public interface ITicketBoardCardLayoutRepository : IRepository<TicketBoardCardLayout, Guid>
{
    Task<TicketBoardCardLayout?> FindWithFieldsAsync(Guid id, CancellationToken cancellationToken = default);

    Task<TicketBoardCardLayout?> FindByBoardIdAsync(Guid boardId, CancellationToken cancellationToken = default);

    Task<List<TicketBoardCardLayout>> GetListByProjectAsync(Guid projectId, CancellationToken cancellationToken = default);
}
