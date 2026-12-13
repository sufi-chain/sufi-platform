using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.MongoDB;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;

public class MongoTicketBoardRepository :
    MongoDbRepository<ITicketingMongoDbContext, TicketBoard, Guid>,
    ITicketBoardRepository
{
    public MongoTicketBoardRepository(IMongoDbContextProvider<ITicketingMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<List<TicketBoard>> GetListAsync(
        Guid? projectId,
        IReadOnlyCollection<Guid>? restrictToProjectIds,
        CancellationToken cancellationToken = default)
    {
        if (restrictToProjectIds is { Count: 0 })
        {
            return [];
        }

        var query = await GetQueryableAsync(GetCancellationToken(cancellationToken));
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
