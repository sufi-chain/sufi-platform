using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.IssueTypes;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.MongoDB;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;

public class MongoTicketIssueTypeRepository :
    MongoDbRepository<ITicketingMongoDbContext, TicketIssueType, Guid>,
    ITicketIssueTypeRepository
{
    public MongoTicketIssueTypeRepository(IMongoDbContextProvider<ITicketingMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<TicketIssueType?> FindByProjectKeyAsync(Guid projectId, string key, CancellationToken cancellationToken = default)
    {
        var normalized = key.Trim().ToLowerInvariant();
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .FirstOrDefaultAsync(item => item.ProjectId == projectId && item.Key == normalized, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<TicketIssueType>> GetListByProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .Where(item => item.ProjectId == projectId)
            .OrderBy(item => item.SortOrder)
            .ThenBy(item => item.Name)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
