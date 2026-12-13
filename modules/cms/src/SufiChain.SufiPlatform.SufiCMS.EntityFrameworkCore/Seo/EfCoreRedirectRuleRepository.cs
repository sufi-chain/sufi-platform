using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCMS.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiCMS.Seo;

public class EfCoreRedirectRuleRepository : EfCoreRepository<ICMSDbContext, RedirectRule, Guid>, IRedirectRuleRepository
{
    public EfCoreRedirectRuleRepository(IDbContextProvider<ICMSDbContext> dbContextProvider) : base(dbContextProvider) { }

    public virtual async Task<RedirectRule?> FindByFromPathAsync(string fromPath, Guid? tenantId = null, CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync()).FirstOrDefaultAsync(x => x.FromPath == fromPath && x.TenantId == tenantId, cancellationToken);
    }

    public virtual async Task<List<RedirectRule>> GetActiveListAsync(Guid? tenantId = null, CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync()).Where(x => x.TenantId == tenantId && x.IsActive).ToListAsync(cancellationToken);
    }
}
