using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCMS.EntityFrameworkCore;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiCMS.Analytics;

public class EfCoreAnalyticsEventRepository : EfCoreRepository<ICMSDbContext, AnalyticsEvent, Guid>, IAnalyticsEventRepository
{
    public EfCoreAnalyticsEventRepository(IDbContextProvider<ICMSDbContext> dbContextProvider) : base(dbContextProvider) { }

    public virtual async Task<List<AnalyticsEvent>> GetListAsync(DateTime? from = null, DateTime? to = null, string? route = null, Guid? tenantId = null, CancellationToken cancellationToken = default)
    {
        var query = (await GetQueryableAsync()).Where(x => x.TenantId == tenantId);
        if (from.HasValue)
        {
            query = query.Where(x => x.OccurredAt >= from.Value);
        }
        if (to.HasValue)
        {
            query = query.Where(x => x.OccurredAt <= to.Value);
        }
        if (!string.IsNullOrWhiteSpace(route))
        {
            query = query.Where(x => x.Route == NormalizeRoute(route));
        }

        return await query.OrderByDescending(x => x.OccurredAt).ToListAsync(cancellationToken);
    }

    protected virtual string NormalizeRoute(string route) => route.StartsWith('/') ? route : "/" + route;
}
