using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCMS.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCMS.Media;
using SufiChain.SufiPlatform.SufiCMS.PendingActions;
using SufiChain.SufiPlatform.SufiCMS.Site;
using SufiChain.SufiPlatform.SufiCMS.Webhooks;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiCMS.EntityFrameworkCore.Repositories;

public class EfCoreSiteSettingsRepository : EfCoreRepository<ICMSDbContext, SiteSettings, Guid>, ISiteSettingsRepository
{
    public EfCoreSiteSettingsRepository(IDbContextProvider<ICMSDbContext> dbContextProvider) : base(dbContextProvider) { }

    public virtual async Task<SiteSettings?> FindCurrentAsync(CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync()).FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }
}

public class EfCoreCmsPendingActionRepository : EfCoreRepository<ICMSDbContext, CmsPendingAction, Guid>, ICmsPendingActionRepository
{
    public EfCoreCmsPendingActionRepository(IDbContextProvider<ICMSDbContext> dbContextProvider) : base(dbContextProvider) { }

    public virtual async Task<List<CmsPendingAction>> GetListByUserAsync(Guid userId, Guid? hooshvareSessionId = null, CmsPendingActionStatus? status = null, Guid? pageId = null, CancellationToken cancellationToken = default)
    {
        var query = (await GetQueryableAsync()).Where(x => x.RequestedByUserId == userId);
        if (hooshvareSessionId.HasValue)
        {
            query = query.Where(x => x.HooshvareSessionId == hooshvareSessionId.Value);
        }
        if (status.HasValue)
        {
            query = query.Where(x => x.Status == status.Value);
        }
        if (pageId.HasValue)
        {
            query = query.Where(x => x.PageId == pageId.Value);
        }

        return await query.OrderByDescending(x => x.CreationTime).ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<long> GetConfirmedCountSinceAsync(CmsPendingActionKind kind, DateTime since, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(x => x.Kind == kind && x.Status == CmsPendingActionStatus.Confirmed && x.ResolvedAt >= since)
            .LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<CmsPendingAction>> GetPendingByKindAsync(CmsPendingActionKind kind, Guid? pageId, DateTime now, CancellationToken cancellationToken = default)
    {
        var query = (await GetQueryableAsync()).Where(x => x.Kind == kind && x.Status == CmsPendingActionStatus.Pending && x.ExpiresAt > now);
        if (pageId.HasValue)
        {
            query = query.Where(x => x.PageId == pageId.Value);
        }

        return await query.OrderByDescending(x => x.CreationTime).ToListAsync(GetCancellationToken(cancellationToken));
    }
}

public class EfCoreCmsMediaUsageRepository : EfCoreRepository<ICMSDbContext, CmsMediaUsage, Guid>, ICmsMediaUsageRepository
{
    public EfCoreCmsMediaUsageRepository(IDbContextProvider<ICMSDbContext> dbContextProvider) : base(dbContextProvider) { }

    public virtual async Task<List<CmsMediaUsage>> GetListByPageAsync(Guid pageId, string? culture = null, CancellationToken cancellationToken = default)
    {
        var query = (await GetQueryableAsync()).Where(x => x.PageId == pageId);
        if (!string.IsNullOrWhiteSpace(culture))
        {
            query = query.Where(x => x.Culture == culture);
        }

        return await query.ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<CmsMediaUsage>> GetListByFileAsync(Guid fileId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync()).Where(x => x.FileId == fileId).ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<Dictionary<Guid, int>> GetPageCountsByFileAsync(IReadOnlyCollection<Guid> fileIds, CancellationToken cancellationToken = default)
    {
        var ids = fileIds.ToList();
        var rows = await (await GetQueryableAsync())
            .Where(x => ids.Contains(x.FileId))
            .Select(x => new { x.FileId, x.PageId })
            .Distinct()
            .ToListAsync(GetCancellationToken(cancellationToken));

        return rows.GroupBy(x => x.FileId).ToDictionary(g => g.Key, g => g.Count());
    }
}

public class EfCoreCmsWebhookSubscriptionRepository : EfCoreRepository<ICMSDbContext, CmsWebhookSubscription, Guid>, ICmsWebhookSubscriptionRepository
{
    public EfCoreCmsWebhookSubscriptionRepository(IDbContextProvider<ICMSDbContext> dbContextProvider) : base(dbContextProvider) { }

    public virtual async Task<List<CmsWebhookSubscription>> GetActiveListAsync(CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync()).Where(x => x.IsActive).ToListAsync(GetCancellationToken(cancellationToken));
    }
}

public class EfCoreCmsWebhookDeliveryRepository : EfCoreRepository<ICMSDbContext, CmsWebhookDelivery, Guid>, ICmsWebhookDeliveryRepository
{
    public EfCoreCmsWebhookDeliveryRepository(IDbContextProvider<ICMSDbContext> dbContextProvider) : base(dbContextProvider) { }

    public virtual async Task<List<CmsWebhookDelivery>> GetListBySubscriptionAsync(Guid subscriptionId, int maxResultCount = 50, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(x => x.SubscriptionId == subscriptionId)
            .OrderByDescending(x => x.CreationTime)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
