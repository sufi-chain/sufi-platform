using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.EntityFrameworkCore.Hooshvare;

public class EfCoreHooshvareDefinitionOverrideRepository :
    EfCoreRepository<IAIHooshvareDbContext, HooshvareDefinitionOverride, Guid>,
    IHooshvareDefinitionOverrideRepository
{
    public EfCoreHooshvareDefinitionOverrideRepository(
        IDbContextProvider<IAIHooshvareDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<HooshvareDefinitionOverride?> FindByHooshvareAsync(
        Guid hooshvareId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .FirstOrDefaultAsync(
                x => x.HooshvareId == hooshvareId,
                GetCancellationToken(cancellationToken));
    }

    public virtual async Task HardDeleteByHooshvareAsync(
        Guid hooshvareId,
        Guid? tenantId,
        CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<ISoftDelete>())
        using (DataFilter.Disable<IMultiTenant>())
        {
            var dbContext = await GetDbContextAsync();
            var dbSet = await GetDbSetAsync();
            var definitionOverride = await dbSet
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(
                    x => x.HooshvareId == hooshvareId && x.TenantId == tenantId,
                    GetCancellationToken(cancellationToken));
            if (definitionOverride == null)
            {
                return;
            }

            dbSet.Remove(definitionOverride);
            await dbContext.SaveChangesAsync(GetCancellationToken(cancellationToken));
        }
    }
}
