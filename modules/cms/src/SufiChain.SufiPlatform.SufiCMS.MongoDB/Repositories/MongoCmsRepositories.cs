using MongoDB.Driver;
using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiCMS.Media;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.PendingActions;
using SufiChain.SufiPlatform.SufiCMS.Site;
using SufiChain.SufiPlatform.SufiCMS.Webhooks;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCMS.MongoDB.Repositories;

public class MongoPageRepository : MongoDbRepository<ICMSMongoDbContext, Page, Guid>, IPageRepository
{
    public MongoPageRepository(IMongoDbContextProvider<ICMSMongoDbContext> dbContextProvider) : base(dbContextProvider) { }

    public virtual async Task<Page?> FindBySlugAsync(string slug, PageKind? kind = null, bool includeDetails = true, CancellationToken cancellationToken = default)
    {
        var normalized = Page.NormalizeSlug(slug);
        var query = (await GetQueryableAsync(cancellationToken)).Where(x => x.Slug == normalized);
        if (kind.HasValue)
        {
            query = query.Where(x => x.Kind == kind.Value);
        }

        return await query.FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<Page>> GetFilteredListAsync(
        PageListFilter filter,
        string? sorting = null,
        int skipCount = 0,
        int maxResultCount = int.MaxValue,
        bool includeDetails = true,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(cancellationToken))
            .ApplyFilter(filter)
            .ApplySorting(sorting)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<long> GetFilteredCountAsync(PageListFilter filter, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(cancellationToken)).ApplyFilter(filter).LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<PageListSummary>> GetListSummariesAsync(
        PageListFilter filter,
        string? sorting = null,
        int skipCount = 0,
        int maxResultCount = int.MaxValue,
        CancellationToken cancellationToken = default)
    {
        var pages = await GetFilteredListAsync(filter, sorting, skipCount, maxResultCount, includeDetails: true, cancellationToken);
        return pages.Select(page => new PageListSummary
        {
            Id = page.Id,
            Kind = page.Kind,
            Slug = page.Slug,
            Status = page.Status,
            DefaultCulture = page.DefaultCulture,
            Title = page.Variants.Count == 0 ? page.Slug : page.GetDefaultVariant().Title,
            Variants = page.Variants.Select(variant => new PageListVariantBit
            {
                Culture = variant.Culture,
                Title = variant.Title,
                ReviewStatus = variant.ReviewStatus
            }).ToList(),
            HasUnpublishedChanges = page.Variants.Any(variant => variant.HasUnpublishedChanges()),
            PublishedAt = page.PublishedAt,
            ScheduledAt = page.ScheduledAt,
            ExpiresAt = page.ExpiresAt,
            IsSectionTemplate = page.IsSectionTemplate,
            ShowInNavigation = page.ShowInNavigation,
            EditLockUserId = page.EditLockUserId,
            EditLockExpiresAt = page.EditLockExpiresAt,
            LastModificationTime = page.LastModificationTime ?? page.CreationTime
        }).ToList();
    }

    public virtual async Task<List<Page>> GetScheduledDueAsync(DateTime now, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(cancellationToken))
            .Where(x => x.ScheduledAt != null && x.ScheduledAt <= now)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<Page>> GetExpiredAsync(DateTime now, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(cancellationToken))
            .Where(x => x.Status == PageStatus.Published && x.ExpiresAt != null && x.ExpiresAt <= now)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<DateTime>> GetScheduleBoundariesAsync(CancellationToken cancellationToken = default)
    {
        var token = GetCancellationToken(cancellationToken);
        var query = await GetQueryableAsync(cancellationToken);
        var scheduled = await query.Where(x => x.ScheduledAt != null).Select(x => x.ScheduledAt!.Value).ToListAsync(token);
        var expires = await query
            .Where(x => x.Status == PageStatus.Published && x.ExpiresAt != null)
            .Select(x => x.ExpiresAt!.Value)
            .ToListAsync(token);
        scheduled.AddRange(expires);
        return scheduled;
    }

    public virtual async Task SetEditLockAsync(Guid id, Guid? userId, DateTime? expiresAt, CancellationToken cancellationToken = default)
    {
        var collection = await GetCollectionAsync(cancellationToken);
        await PageEditLockDocuments.AssignAsync(
            collection,
            id,
            CurrentTenant.Id,
            userId,
            expiresAt,
            GetCancellationToken(cancellationToken));
    }

    public virtual async Task<int> TryAcquireEditLockAsync(Guid id, Guid userId, DateTime now, DateTime expiresAt, CancellationToken cancellationToken = default)
    {
        var collection = await GetCollectionAsync(cancellationToken);
        var matched = await PageEditLockDocuments.TryAcquireAsync(
            collection,
            id,
            CurrentTenant.Id,
            userId,
            now,
            expiresAt,
            GetCancellationToken(cancellationToken));
        return matched > int.MaxValue ? int.MaxValue : (int)matched;
    }

    public virtual async Task<int> TryTakeOverEditLockAsync(Guid id, Guid userId, DateTime expiresAt, CancellationToken cancellationToken = default)
    {
        var collection = await GetCollectionAsync(cancellationToken);
        var matched = await PageEditLockDocuments.TryTakeOverAsync(
            collection,
            id,
            CurrentTenant.Id,
            userId,
            expiresAt,
            GetCancellationToken(cancellationToken));
        return matched > int.MaxValue ? int.MaxValue : (int)matched;
    }

    public virtual async Task<int> TryReleaseEditLockAsync(Guid id, Guid userId, CancellationToken cancellationToken = default)
    {
        var collection = await GetCollectionAsync(cancellationToken);
        var matched = await PageEditLockDocuments.TryReleaseAsync(
            collection,
            id,
            CurrentTenant.Id,
            userId,
            GetCancellationToken(cancellationToken));
        return matched > int.MaxValue ? int.MaxValue : (int)matched;
    }
}

/// <summary>Updates edit-lock fields without replacing the page document, so audit fields stay unchanged.</summary>
public static class PageEditLockDocuments
{
    public static Task AssignAsync(
        IMongoCollection<Page> pages,
        Guid id,
        Guid? tenantId,
        Guid? userId,
        DateTime? expiresAt,
        CancellationToken cancellationToken = default)
    {
        var filter = Builders<Page>.Filter.Eq(page => page.Id, id)
            & Builders<Page>.Filter.Eq(page => page.TenantId, tenantId);
        return pages.UpdateOneAsync(filter, Assignment(userId, expiresAt), cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Sets the lock when it is free, expired, missing an expiry, or already held by <paramref name="userId"/>.
    /// A null or absent expiry is not a live lock. Returns the number of documents that matched.
    /// </summary>
    public static async Task<long> TryAcquireAsync(
        IMongoCollection<Page> pages,
        Guid id,
        Guid? tenantId,
        Guid userId,
        DateTime now,
        DateTime expiresAt,
        CancellationToken cancellationToken = default)
    {
        var builder = Builders<Page>.Filter;
        var filter = builder.Eq(page => page.Id, id)
            & builder.Eq(page => page.TenantId, tenantId)
            & (builder.Eq(page => page.EditLockUserId, (Guid?)null)
                | builder.Eq(page => page.EditLockExpiresAt, (DateTime?)null)
                | builder.Lt(page => page.EditLockExpiresAt, now)
                | builder.Eq(page => page.EditLockUserId, userId));
        var result = await pages.UpdateOneAsync(filter, Assignment(userId, expiresAt), cancellationToken: cancellationToken);
        return result.MatchedCount;
    }

    /// <summary>Replaces any holder. Returns the number of documents that matched.</summary>
    public static async Task<long> TryTakeOverAsync(
        IMongoCollection<Page> pages,
        Guid id,
        Guid? tenantId,
        Guid userId,
        DateTime expiresAt,
        CancellationToken cancellationToken = default)
    {
        var filter = Builders<Page>.Filter.Eq(page => page.Id, id)
            & Builders<Page>.Filter.Eq(page => page.TenantId, tenantId);
        var result = await pages.UpdateOneAsync(filter, Assignment(userId, expiresAt), cancellationToken: cancellationToken);
        return result.MatchedCount;
    }

    /// <summary>Clears the lock only while <paramref name="userId"/> still holds it.</summary>
    public static async Task<long> TryReleaseAsync(
        IMongoCollection<Page> pages,
        Guid id,
        Guid? tenantId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var builder = Builders<Page>.Filter;
        var filter = builder.Eq(page => page.Id, id)
            & builder.Eq(page => page.TenantId, tenantId)
            & builder.Eq(page => page.EditLockUserId, userId);
        var result = await pages.UpdateOneAsync(filter, Assignment(null, null), cancellationToken: cancellationToken);
        return result.MatchedCount;
    }

    private static UpdateDefinition<Page> Assignment(Guid? userId, DateTime? expiresAt) =>
        Builders<Page>.Update
            .Set(page => page.EditLockUserId, userId)
            .Set(page => page.EditLockExpiresAt, expiresAt);
}

public class MongoPageRevisionRepository : MongoDbRepository<ICMSMongoDbContext, PageRevision, Guid>, IPageRevisionRepository
{
    public MongoPageRevisionRepository(IMongoDbContextProvider<ICMSMongoDbContext> dbContextProvider) : base(dbContextProvider) { }

    public virtual async Task<List<PageRevision>> GetListByPageAsync(Guid? pageId, string culture, int maxResultCount = 50, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(cancellationToken))
            .Where(x => x.PageId == pageId && x.Culture == culture)
            .OrderByDescending(x => x.LastSavedAt)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<PageRevision?> FindLatestAsync(Guid? pageId, string culture, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(cancellationToken))
            .Where(x => x.PageId == pageId && x.Culture == culture)
            .OrderByDescending(x => x.LastSavedAt)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<long> GetCountSinceAsync(PageRevisionSource source, DateTime since, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(cancellationToken))
            .Where(x => x.Source == source && x.CreationTime >= since)
            .LongCountAsync(GetCancellationToken(cancellationToken));
    }
}

public class MongoCmsPreviewShareTokenRepository : MongoDbRepository<ICMSMongoDbContext, CmsPreviewShareToken, Guid>, ICmsPreviewShareTokenRepository
{
    public MongoCmsPreviewShareTokenRepository(IMongoDbContextProvider<ICMSMongoDbContext> dbContextProvider) : base(dbContextProvider) { }

    public virtual async Task<CmsPreviewShareToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(cancellationToken))
            .Where(x => x.TokenHash == tokenHash)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }
}

public class MongoSiteSettingsRepository : MongoDbRepository<ICMSMongoDbContext, SiteSettings, Guid>, ISiteSettingsRepository
{
    public MongoSiteSettingsRepository(IMongoDbContextProvider<ICMSMongoDbContext> dbContextProvider) : base(dbContextProvider) { }

    public virtual async Task<SiteSettings?> FindCurrentAsync(CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(cancellationToken)).FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }
}

public class MongoCmsPendingActionRepository : MongoDbRepository<ICMSMongoDbContext, CmsPendingAction, Guid>, ICmsPendingActionRepository
{
    public MongoCmsPendingActionRepository(IMongoDbContextProvider<ICMSMongoDbContext> dbContextProvider) : base(dbContextProvider) { }

    public virtual async Task<List<CmsPendingAction>> GetListByUserAsync(Guid userId, Guid? hooshvareSessionId = null, CmsPendingActionStatus? status = null, Guid? pageId = null, CancellationToken cancellationToken = default)
    {
        var query = (await GetQueryableAsync(cancellationToken)).Where(x => x.RequestedByUserId == userId);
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
        return await (await GetQueryableAsync(cancellationToken))
            .Where(x => x.Kind == kind && x.Status == CmsPendingActionStatus.Confirmed && x.ResolvedAt >= since)
            .LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<CmsPendingAction>> GetPendingByKindAsync(CmsPendingActionKind kind, Guid? pageId, DateTime now, CancellationToken cancellationToken = default)
    {
        var query = (await GetQueryableAsync(cancellationToken)).Where(x => x.Kind == kind && x.Status == CmsPendingActionStatus.Pending && x.ExpiresAt > now);
        if (pageId.HasValue)
        {
            query = query.Where(x => x.PageId == pageId.Value);
        }

        return await query.OrderByDescending(x => x.CreationTime).ToListAsync(GetCancellationToken(cancellationToken));
    }
}

public class MongoCmsMediaUsageRepository : MongoDbRepository<ICMSMongoDbContext, CmsMediaUsage, Guid>, ICmsMediaUsageRepository
{
    public MongoCmsMediaUsageRepository(IMongoDbContextProvider<ICMSMongoDbContext> dbContextProvider) : base(dbContextProvider) { }

    public virtual async Task<List<CmsMediaUsage>> GetListByPageAsync(Guid pageId, string? culture = null, CancellationToken cancellationToken = default)
    {
        var query = (await GetQueryableAsync(cancellationToken)).Where(x => x.PageId == pageId);
        if (!string.IsNullOrWhiteSpace(culture))
        {
            query = query.Where(x => x.Culture == culture);
        }

        return await query.ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<CmsMediaUsage>> GetListByFileAsync(Guid fileId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(cancellationToken)).Where(x => x.FileId == fileId).ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<Dictionary<Guid, int>> GetPageCountsByFileAsync(IReadOnlyCollection<Guid> fileIds, CancellationToken cancellationToken = default)
    {
        var ids = fileIds.ToList();
        var rows = await (await GetQueryableAsync(cancellationToken))
            .Where(x => ids.Contains(x.FileId))
            .ToListAsync(GetCancellationToken(cancellationToken));

        return rows
            .GroupBy(x => x.FileId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.PageId).Distinct().Count());
    }
}

public class MongoCmsWebhookSubscriptionRepository : MongoDbRepository<ICMSMongoDbContext, CmsWebhookSubscription, Guid>, ICmsWebhookSubscriptionRepository
{
    public MongoCmsWebhookSubscriptionRepository(IMongoDbContextProvider<ICMSMongoDbContext> dbContextProvider) : base(dbContextProvider) { }

    public virtual async Task<List<CmsWebhookSubscription>> GetActiveListAsync(CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(cancellationToken)).Where(x => x.IsActive).ToListAsync(GetCancellationToken(cancellationToken));
    }
}

public class MongoCmsWebhookDeliveryRepository : MongoDbRepository<ICMSMongoDbContext, CmsWebhookDelivery, Guid>, ICmsWebhookDeliveryRepository
{
    public MongoCmsWebhookDeliveryRepository(IMongoDbContextProvider<ICMSMongoDbContext> dbContextProvider) : base(dbContextProvider) { }

    public virtual async Task<List<CmsWebhookDelivery>> GetListBySubscriptionAsync(Guid subscriptionId, int maxResultCount = 50, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(cancellationToken))
            .Where(x => x.SubscriptionId == subscriptionId)
            .OrderByDescending(x => x.CreationTime)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
