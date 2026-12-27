using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Sla;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.EntityFrameworkCore.Repositories;

public class EfCoreSlaPolicyRepository :
    EfCoreRepository<ITicketingDbContext, SlaPolicy, Guid>,
    ISlaPolicyRepository
{
    public EfCoreSlaPolicyRepository(IDbContextProvider<ITicketingDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public override async Task<IQueryable<SlaPolicy>> WithDetailsAsync()
    {
        return (await GetQueryableAsync()).Include(x => x.Targets);
    }

    public virtual async Task<SlaPolicy?> FindBestAsync(
        TicketPriority priority,
        Guid? projectId,
        Guid? categoryId,
        Guid? tenantId = null,
        CancellationToken cancellationToken = default)
    {
        var policies = await (await GetQueryableAsync())
            .Include(x => x.Targets)
            .Where(x => x.IsActive)
            .ToListAsync(GetCancellationToken(cancellationToken));

        return policies
            .Where(p => p.FindTarget(priority) != null)
            .Select(p => new { Policy = p, Score = GetSpecificityScore(p, projectId, categoryId) })
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.Policy.Name)
            .Select(x => x.Policy)
            .FirstOrDefault();
    }

    public virtual async Task<List<SlaPolicy>> GetActiveListAsync(
        Guid? tenantId = null,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Include(x => x.Targets)
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    protected virtual int GetSpecificityScore(SlaPolicy policy, Guid? projectId, Guid? categoryId)
    {
        if (policy.ProjectId != null && policy.CategoryId != null)
        {
            return policy.ProjectId == projectId && policy.CategoryId == categoryId ? 3 : 0;
        }

        if (policy.ProjectId != null && policy.CategoryId == null)
        {
            return policy.ProjectId == projectId ? 2 : 0;
        }

        if (policy.ProjectId == null && policy.CategoryId == null)
        {
            return 1;
        }

        return 0;
    }
}
