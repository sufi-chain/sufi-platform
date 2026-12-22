using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.EntityFrameworkCore.Hooshvare;

public class EfCoreHooshvareDefinitionRepository :
    EfCoreRepository<IAIHooshvareDbContext, HooshvareDefinition, Guid>,
    IHooshvareDefinitionRepository
{
    public EfCoreHooshvareDefinitionRepository(IDbContextProvider<IAIHooshvareDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<HooshvareDefinition?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<IMultiTenant>())
        using (DataFilter.Disable<ISoftDelete>())
        {
            var dbSet = await GetDbSetAsync();
            return await dbSet
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        }
    }

    public virtual async Task<HooshvareDefinition?> FindByKeyAsync(
        string key,
        Guid? tenantId,
        CancellationToken cancellationToken = default)
    {
        Check.NotNullOrWhiteSpace(key, nameof(key));

        using (DataFilter.Disable<IMultiTenant>())
        using (DataFilter.Disable<ISoftDelete>())
        {
            var dbSet = await GetDbSetAsync();
            var query = dbSet.IgnoreQueryFilters().Where(x => x.Key == key);
            // Compare host rows with a constant null. A nullable parameter does not
            // reliably become SQL IS NULL, and it must not match a tenant row.
            query = tenantId.HasValue
                ? query.Where(x => x.TenantId == tenantId.Value)
                : query.Where(x => x.TenantId == null);
            // Soft-delete unique keys can leave a deleted row beside a live replacement.
            return await query
                .OrderBy(x => x.IsDeleted)
                .FirstOrDefaultAsync(cancellationToken);
        }
    }

    public virtual async Task HardDeleteByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        var normalizedIds = ids.Distinct().ToList();
        if (normalizedIds.Count == 0)
        {
            return;
        }

        var dbContext = await GetDbContextAsync();
        var dbSet = await GetDbSetAsync();

        using (DataFilter.Disable<IMultiTenant>())
        using (DataFilter.Disable<ISoftDelete>())
        {
            var entities = await dbSet
                .IgnoreQueryFilters()
                .Where(x => normalizedIds.Contains(x.Id))
                .ToListAsync(cancellationToken);

            if (entities.Count == 0)
            {
                return;
            }

            dbSet.RemoveRange(entities);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
