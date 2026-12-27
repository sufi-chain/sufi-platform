using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Boards;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.MongoDB;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;

public class MongoTicketBoardCardLayoutRepository :
    MongoDbRepository<ITicketingMongoDbContext, TicketBoardCardLayout, Guid>,
    ITicketBoardCardLayoutRepository
{
    public MongoTicketBoardCardLayoutRepository(IMongoDbContextProvider<ITicketingMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<TicketBoardCardLayout?> FindWithFieldsAsync(Guid id, CancellationToken cancellationToken = default) =>
        await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .FirstOrDefaultAsync(layout => layout.Id == id, GetCancellationToken(cancellationToken));

    public virtual async Task<TicketBoardCardLayout?> FindByBoardIdAsync(Guid boardId, CancellationToken cancellationToken = default) =>
        await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .FirstOrDefaultAsync(layout => layout.BoardId == boardId, GetCancellationToken(cancellationToken));

    public virtual async Task<List<TicketBoardCardLayout>> GetListByProjectAsync(Guid projectId, CancellationToken cancellationToken = default) =>
        await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .Where(layout => layout.ProjectId == projectId)
            .OrderBy(layout => layout.DisplayName)
            .ToListAsync(GetCancellationToken(cancellationToken));
}
