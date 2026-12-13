using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.MongoDB;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;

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
