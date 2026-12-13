using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore.Repositories;

public class EfCoreTicketBoardRepository :
    EfCoreRepository<ITicketingDbContext, TicketBoard, Guid>,
    ITicketBoardRepository
{
    public EfCoreTicketBoardRepository(IDbContextProvider<ITicketingDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public override async Task<IQueryable<TicketBoard>> WithDetailsAsync() =>
        (await GetQueryableAsync()).Include(board => board.Columns);

    public virtual async Task<List<TicketBoard>> GetListAsync(
        Guid? projectId,
        IReadOnlyCollection<Guid>? restrictToProjectIds,
        CancellationToken cancellationToken = default)
    {
        if (restrictToProjectIds is { Count: 0 })
        {
            return [];
        }

        var query = await WithDetailsAsync();
        if (projectId.HasValue)
        {
            query = query.Where(board => board.ProjectId == projectId.Value);
        }

        if (restrictToProjectIds != null)
        {
            var ids = restrictToProjectIds.ToList();
            query = query.Where(board => ids.Contains(board.ProjectId));
        }

        return await query.OrderBy(board => board.Name).ToListAsync(GetCancellationToken(cancellationToken));
    }
}
