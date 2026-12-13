using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCMS;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using SufiChain.SufiPlatform.SufiCMS.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCMS.Delivery;

public class EfCoreCmsCustomDomainRepository
    : EfCoreRepository<ICMSDbContext, CmsCustomDomain, Guid>, ICmsCustomDomainRepository
{
    public EfCoreCmsCustomDomainRepository(IDbContextProvider<ICMSDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<CmsCustomDomain?> FindByTenantAndHostAsync(
        Guid tenantId,
        string host,
        CancellationToken cancellationToken = default)
    {
        var normalized = CmsPublicHosts.Normalize(host);
        if (string.IsNullOrEmpty(normalized))
        {
            return null;
        }

        using (DataFilter.Disable<IMultiTenant>())
        {
            return await (await GetQueryableAsync())
                .FirstOrDefaultAsync(
                    x => x.TenantId == tenantId && x.Host == normalized,
                    GetCancellationToken(cancellationToken));
        }
    }

    public virtual async Task<CmsCustomDomain?> FindVerifiedByHostAsync(string host, CancellationToken cancellationToken = default)
    {
        var normalized = CmsPublicHosts.Normalize(host);
        if (string.IsNullOrEmpty(normalized))
        {
            return null;
        }

        using (DataFilter.Disable<IMultiTenant>())
        {
            return await (await GetQueryableAsync())
                .FirstOrDefaultAsync(
                    x => x.Host == normalized && x.Status == CmsCustomDomainStatus.Verified,
                    GetCancellationToken(cancellationToken));
        }
    }

    public virtual async Task<List<CmsCustomDomain>> GetVerifiedListAsync(CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            return await (await GetQueryableAsync())
                .Where(x => x.Status == CmsCustomDomainStatus.Verified)
                .ToListAsync(GetCancellationToken(cancellationToken));
        }
    }
}
