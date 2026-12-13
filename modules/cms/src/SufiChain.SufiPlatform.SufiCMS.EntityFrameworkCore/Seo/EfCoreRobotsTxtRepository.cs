using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCMS.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiCMS.Seo;

public class EfCoreRobotsTxtRepository : EfCoreRepository<ICMSDbContext, RobotsTxt, Guid>, IRobotsTxtRepository
{
    public EfCoreRobotsTxtRepository(IDbContextProvider<ICMSDbContext> dbContextProvider) : base(dbContextProvider) { }

    public virtual async Task<RobotsTxt?> GetAsync(Guid? tenantId = null, CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync()).FirstOrDefaultAsync(x => x.TenantId == tenantId, cancellationToken);
    }
}
