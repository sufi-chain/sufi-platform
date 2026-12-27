using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiWorks.Repositories;

public class EfCoreHelpDeskProjectRepository :
    EfCoreRepository<IHelpDeskDbContext, HelpDeskProject, Guid>,
    IHelpDeskProjectRepository
{
    public EfCoreHelpDeskProjectRepository(IDbContextProvider<IHelpDeskDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<HelpDeskProject?> FindBySlugAsync(
        string slug,
        bool includeDetails = true,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .FirstOrDefaultAsync(x => x.Slug == slug, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<HelpDeskProject?> FindByKeyAsync(
        string key,
        bool includeDetails = true,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .FirstOrDefaultAsync(x => x.Key == key, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<HelpDeskProject?> FindByNameAsync(
        string name,
        bool includeDetails = true,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .FirstOrDefaultAsync(x => x.Name == name, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<HelpDeskProject>> GetActiveListAsync(
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
