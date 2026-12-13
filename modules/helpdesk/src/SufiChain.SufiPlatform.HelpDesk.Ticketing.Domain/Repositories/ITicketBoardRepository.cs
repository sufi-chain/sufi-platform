using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;

public interface ITicketBoardRepository : IRepository<TicketBoard, Guid>
{
    Task<List<TicketBoard>> GetListAsync(
        Guid? projectId,
        IReadOnlyCollection<Guid>? restrictToProjectIds,
        CancellationToken cancellationToken = default);
}
