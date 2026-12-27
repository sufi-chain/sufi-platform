using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.MongoDB;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiWorks.Repositories;

public class MongoHelpDeskProjectRepository :
    MongoDbRepository<IHelpDeskMongoDbContext, HelpDeskProject, Guid>,
    IHelpDeskProjectRepository
{
    public MongoHelpDeskProjectRepository(IMongoDbContextProvider<IHelpDeskMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<HelpDeskProject?> FindBySlugAsync(
        string slug,
        bool includeDetails = true,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .FirstOrDefaultAsync(x => x.Slug == slug, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<HelpDeskProject?> FindByKeyAsync(
        string key,
        bool includeDetails = true,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .FirstOrDefaultAsync(x => x.Key == key, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<HelpDeskProject?> FindByNameAsync(
        string name,
        bool includeDetails = true,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .FirstOrDefaultAsync(x => x.Name == name, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<HelpDeskProject>> GetActiveListAsync(
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
