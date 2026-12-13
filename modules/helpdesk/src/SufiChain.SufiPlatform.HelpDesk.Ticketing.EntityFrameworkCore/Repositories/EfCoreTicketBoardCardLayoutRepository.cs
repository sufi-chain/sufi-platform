using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore.Repositories;

public class EfCoreTicketBoardCardLayoutRepository :
    EfCoreRepository<ITicketingDbContext, TicketBoardCardLayout, Guid>,
    ITicketBoardCardLayoutRepository
{
    public EfCoreTicketBoardCardLayoutRepository(IDbContextProvider<ITicketingDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public override async Task<IQueryable<TicketBoardCardLayout>> WithDetailsAsync() =>
        (await GetQueryableAsync()).Include(layout => layout.Fields);

    public virtual async Task<TicketBoardCardLayout?> FindWithFieldsAsync(Guid id, CancellationToken cancellationToken = default) =>
        await (await WithDetailsAsync())
            .FirstOrDefaultAsync(layout => layout.Id == id, GetCancellationToken(cancellationToken));

    public virtual async Task<TicketBoardCardLayout?> FindByBoardIdAsync(Guid boardId, CancellationToken cancellationToken = default) =>
        await (await WithDetailsAsync())
            .FirstOrDefaultAsync(layout => layout.BoardId == boardId, GetCancellationToken(cancellationToken));

    public virtual async Task<List<TicketBoardCardLayout>> GetListByProjectAsync(Guid projectId, CancellationToken cancellationToken = default) =>
        await (await WithDetailsAsync())
            .Where(layout => layout.ProjectId == projectId)
            .OrderBy(layout => layout.DisplayName)
            .ToListAsync(GetCancellationToken(cancellationToken));
}
