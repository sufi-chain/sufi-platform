using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCMS.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiCMS.Pages;

public class EfCorePageRepository : EfCoreRepository<ICMSDbContext, Page, Guid>, IPageRepository
{
    public EfCorePageRepository(IDbContextProvider<ICMSDbContext> dbContextProvider) : base(dbContextProvider) { }

    public override async Task<IQueryable<Page>> WithDetailsAsync()
    {
        return (await GetQueryableAsync()).Include(x => x.Variants);
    }

    public virtual async Task<Page?> FindBySlugAsync(string slug, PageKind? kind = null, bool includeDetails = true, CancellationToken cancellationToken = default)
    {
        var normalized = Page.NormalizeSlug(slug);
        var query = includeDetails ? await WithDetailsAsync() : await GetQueryableAsync();
        query = query.Where(x => x.Slug == normalized);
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
        var query = includeDetails ? await WithDetailsAsync() : await GetQueryableAsync();
        return await query
            .ApplyFilter(filter)
            .ApplySorting(sorting)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<long> GetFilteredCountAsync(PageListFilter filter, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync()).ApplyFilter(filter).LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<PageListSummary>> GetListSummariesAsync(
        PageListFilter filter,
        string? sorting = null,
        int skipCount = 0,
        int maxResultCount = int.MaxValue,
        CancellationToken cancellationToken = default)
    {
        var rows = await (await GetQueryableAsync())
            .ApplyFilter(filter)
            .ApplySorting(sorting)
            .Skip(skipCount)
            .Take(maxResultCount)
            .Select(page => new PageListSummary
            {
                Id = page.Id,
                Kind = page.Kind,
                Slug = page.Slug,
                Status = page.Status,
                DefaultCulture = page.DefaultCulture,
                Variants = page.Variants.Select(variant => new PageListVariantBit
                {
                    Culture = variant.Culture,
                    Title = variant.Title,
                    ReviewStatus = variant.ReviewStatus
                }).ToList(),
                HasUnpublishedChanges = page.Variants.Any(variant =>
                    !variant.IsPublished
                    || variant.DraftHtml != variant.PublishedHtml
                    || variant.DraftCss != variant.PublishedCss
                    || variant.DraftJs != variant.PublishedJs
                    || variant.Title != variant.PublishedTitle
                    || variant.Excerpt != variant.PublishedExcerpt
                    || variant.CoverImageFileId != variant.PublishedCoverImageFileId
                    || variant.MetaTitle != variant.PublishedMetaTitle
                    || variant.MetaDescription != variant.PublishedMetaDescription
                    || variant.OgImageFileId != variant.PublishedOgImageFileId
                    || variant.CanonicalUrl != variant.PublishedCanonicalUrl
                    || variant.NoIndex != variant.PublishedNoIndex),
                PublishedAt = page.PublishedAt,
                ScheduledAt = page.ScheduledAt,
                ExpiresAt = page.ExpiresAt,
                IsSectionTemplate = page.IsSectionTemplate,
                ShowInNavigation = page.ShowInNavigation,
                EditLockUserId = page.EditLockUserId,
                EditLockExpiresAt = page.EditLockExpiresAt,
                LastModificationTime = page.LastModificationTime ?? page.CreationTime
            })
            .ToListAsync(GetCancellationToken(cancellationToken));

        foreach (var row in rows)
        {
            row.Title = PageListSummary.ChooseTitle(row.Slug, row.DefaultCulture, row.Variants);
        }

        return rows;
    }

    public virtual async Task<List<Page>> GetScheduledDueAsync(DateTime now, CancellationToken cancellationToken = default)
    {
        return await (await WithDetailsAsync())
            .Where(x => x.ScheduledAt != null && x.ScheduledAt <= now)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<Page>> GetExpiredAsync(DateTime now, CancellationToken cancellationToken = default)
    {
        return await (await WithDetailsAsync())
            .Where(x => x.Status == PageStatus.Published && x.ExpiresAt != null && x.ExpiresAt <= now)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<DateTime>> GetScheduleBoundariesAsync(CancellationToken cancellationToken = default)
    {
        var token = GetCancellationToken(cancellationToken);
        var query = await GetQueryableAsync();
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
        await PageEditLockColumns.ApplyAsync(await GetQueryableAsync(), id, userId, expiresAt, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<int> TryAcquireEditLockAsync(Guid id, Guid userId, DateTime now, DateTime expiresAt, CancellationToken cancellationToken = default)
    {
        return await PageEditLockColumns.TryAcquireAsync(
            await GetQueryableAsync(),
            id,
            userId,
            now,
            expiresAt,
            GetCancellationToken(cancellationToken));
    }

    public virtual async Task<int> TryTakeOverEditLockAsync(Guid id, Guid userId, DateTime expiresAt, CancellationToken cancellationToken = default)
    {
        return await PageEditLockColumns.TryTakeOverAsync(
            await GetQueryableAsync(),
            id,
            userId,
            expiresAt,
            GetCancellationToken(cancellationToken));
    }

    public virtual async Task<int> TryReleaseEditLockAsync(Guid id, Guid userId, CancellationToken cancellationToken = default)
    {
        return await PageEditLockColumns.TryReleaseAsync(
            await GetQueryableAsync(),
            id,
            userId,
            GetCancellationToken(cancellationToken));
    }
}

/// <summary>Updates edit-lock columns without loading the page, so ABP audit fields stay unchanged.</summary>
public static class PageEditLockColumns
{
    public static Task ApplyAsync(
        IQueryable<Page> pages,
        Guid id,
        Guid? userId,
        DateTime? expiresAt,
        CancellationToken cancellationToken = default)
    {
        return pages.Where(page => page.Id == id).ExecuteUpdateAsync(
            setters => setters
                .SetProperty(page => page.EditLockUserId, userId)
                .SetProperty(page => page.EditLockExpiresAt, expiresAt),
            cancellationToken);
    }

    /// <summary>
    /// Updates the lock columns only when the row is free, expired, missing an expiry, or already held by <paramref name="userId"/>.
    /// A null expiry is not a live lock. Returns the number of rows updated.
    /// </summary>
    public static Task<int> TryAcquireAsync(
        IQueryable<Page> pages,
        Guid id,
        Guid userId,
        DateTime now,
        DateTime expiresAt,
        CancellationToken cancellationToken = default)
    {
        return pages.Where(page => page.Id == id &&
                (page.EditLockUserId == null || page.EditLockExpiresAt == null || page.EditLockExpiresAt < now || page.EditLockUserId == userId))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(page => page.EditLockUserId, userId)
                    .SetProperty(page => page.EditLockExpiresAt, expiresAt),
                cancellationToken);
    }

    /// <summary>Replaces whatever holder is stored. Returns the number of rows updated.</summary>
    public static Task<int> TryTakeOverAsync(
        IQueryable<Page> pages,
        Guid id,
        Guid userId,
        DateTime expiresAt,
        CancellationToken cancellationToken = default)
    {
        return pages.Where(page => page.Id == id).ExecuteUpdateAsync(
            setters => setters
                .SetProperty(page => page.EditLockUserId, userId)
                .SetProperty(page => page.EditLockExpiresAt, expiresAt),
            cancellationToken);
    }

    /// <summary>Clears the lock only while <paramref name="userId"/> still holds it.</summary>
    public static Task<int> TryReleaseAsync(
        IQueryable<Page> pages,
        Guid id,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return pages.Where(page => page.Id == id && page.EditLockUserId == userId).ExecuteUpdateAsync(
            setters => setters
                .SetProperty(page => page.EditLockUserId, (Guid?)null)
                .SetProperty(page => page.EditLockExpiresAt, (DateTime?)null),
            cancellationToken);
    }
}

public class EfCorePageRevisionRepository : EfCoreRepository<ICMSDbContext, PageRevision, Guid>, IPageRevisionRepository
{
    public EfCorePageRevisionRepository(IDbContextProvider<ICMSDbContext> dbContextProvider) : base(dbContextProvider) { }

    public virtual async Task<List<PageRevision>> GetListByPageAsync(Guid? pageId, string culture, int maxResultCount = 50, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(x => x.PageId == pageId && x.Culture == culture)
            .OrderByDescending(x => x.LastSavedAt)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<PageRevision?> FindLatestAsync(Guid? pageId, string culture, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(x => x.PageId == pageId && x.Culture == culture)
            .OrderByDescending(x => x.LastSavedAt)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<long> GetCountSinceAsync(PageRevisionSource source, DateTime since, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(x => x.Source == source && x.CreationTime >= since)
            .LongCountAsync(GetCancellationToken(cancellationToken));
    }
}

public class EfCoreCmsPreviewShareTokenRepository : EfCoreRepository<ICMSDbContext, CmsPreviewShareToken, Guid>, ICmsPreviewShareTokenRepository
{
    public EfCoreCmsPreviewShareTokenRepository(IDbContextProvider<ICMSDbContext> dbContextProvider) : base(dbContextProvider) { }

    public virtual async Task<CmsPreviewShareToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync()).FirstOrDefaultAsync(x => x.TokenHash == tokenHash, GetCancellationToken(cancellationToken));
    }
}
