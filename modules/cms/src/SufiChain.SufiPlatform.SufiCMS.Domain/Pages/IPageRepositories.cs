using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiCMS.Pages;

public class PageListFilter
{
    public PageKind? Kind { get; set; }
    public PageStatus? Status { get; set; }
    public PageReviewStatus? ReviewStatus { get; set; }
    public string? Text { get; set; }
    public bool? IsSectionTemplate { get; set; }
    public bool? ShowInNavigation { get; set; }
}

public interface IPageRepository : IRepository<Page, Guid>
{
    Task<Page?> FindBySlugAsync(string slug, PageKind? kind = null, bool includeDetails = true, CancellationToken cancellationToken = default);

    Task<List<Page>> GetFilteredListAsync(
        PageListFilter filter,
        string? sorting = null,
        int skipCount = 0,
        int maxResultCount = int.MaxValue,
        bool includeDetails = true,
        CancellationToken cancellationToken = default);

    Task<long> GetFilteredCountAsync(PageListFilter filter, CancellationToken cancellationToken = default);

    /// <summary>Paged list rows. Does not load variant HTML, CSS, or script.</summary>
    Task<List<PageListSummary>> GetListSummariesAsync(
        PageListFilter filter,
        string? sorting = null,
        int skipCount = 0,
        int maxResultCount = int.MaxValue,
        CancellationToken cancellationToken = default);

    Task<List<Page>> GetScheduledDueAsync(DateTime now, CancellationToken cancellationToken = default);

    Task<List<Page>> GetExpiredAsync(DateTime now, CancellationToken cancellationToken = default);

    /// <summary>Scheduled publish times and published expiry times. The delivery stamp and Cache-Control both read this list.</summary>
    Task<List<DateTime>> GetScheduleBoundariesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes only the edit-lock columns. Opening the editor must not update the page aggregate's audit fields.
    /// </summary>
    Task SetEditLockAsync(Guid id, Guid? userId, DateTime? expiresAt, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes only the edit-lock columns when the lock is free, expired, missing an expiry, or already held by <paramref name="userId"/>.
    /// Returns the number of pages updated. Zero means another user holds a live lock.
    /// </summary>
    Task<int> TryAcquireEditLockAsync(Guid id, Guid userId, DateTime now, DateTime expiresAt, CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces any holder. Returns the number of pages updated.
    /// </summary>
    Task<int> TryTakeOverEditLockAsync(Guid id, Guid userId, DateTime expiresAt, CancellationToken cancellationToken = default);

    /// <summary>
    /// Clears the lock only when <paramref name="userId"/> still holds it. Returns the number of pages updated.
    /// </summary>
    Task<int> TryReleaseEditLockAsync(Guid id, Guid userId, CancellationToken cancellationToken = default);
}

public interface IPageRevisionRepository : IRepository<PageRevision, Guid>
{
    Task<List<PageRevision>> GetListByPageAsync(Guid? pageId, string culture, int maxResultCount = 50, CancellationToken cancellationToken = default);

    Task<PageRevision?> FindLatestAsync(Guid? pageId, string culture, CancellationToken cancellationToken = default);

    Task<long> GetCountSinceAsync(PageRevisionSource source, DateTime since, CancellationToken cancellationToken = default);
}

public interface ICmsPreviewShareTokenRepository : IRepository<CmsPreviewShareToken, Guid>
{
    Task<CmsPreviewShareToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken = default);
}

public static class PageQueryExtensions
{
    public static IQueryable<Page> ApplyFilter(this IQueryable<Page> query, PageListFilter filter)
    {
        if (filter.Kind.HasValue)
        {
            query = query.Where(x => x.Kind == filter.Kind.Value);
        }
        if (filter.Status.HasValue)
        {
            query = query.Where(x => x.Status == filter.Status.Value);
        }
        if (filter.ReviewStatus.HasValue)
        {
            query = query.Where(x => x.Variants.Any(v => v.ReviewStatus == filter.ReviewStatus.Value));
        }
        if (filter.IsSectionTemplate.HasValue)
        {
            query = query.Where(x => x.IsSectionTemplate == filter.IsSectionTemplate.Value);
        }
        if (filter.ShowInNavigation.HasValue)
        {
            query = query.Where(x => x.ShowInNavigation == filter.ShowInNavigation.Value);
        }
        if (!string.IsNullOrWhiteSpace(filter.Text))
        {
            var text = filter.Text.Trim();
            query = query.Where(x => x.Slug.Contains(text) || x.Variants.Any(v => v.Title.Contains(text)));
        }

        return query;
    }

    public static IQueryable<Page> ApplySorting(this IQueryable<Page> query, string? sorting)
    {
        return (sorting ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "slug" or "slug asc" => query.OrderBy(x => x.Slug),
            "slug desc" => query.OrderByDescending(x => x.Slug),
            "publishedat" or "publishedat asc" => query.OrderBy(x => x.PublishedAt),
            "publishedat desc" => query.OrderByDescending(x => x.PublishedAt),
            "navigationorder" or "navigationorder asc" => query.OrderBy(x => x.NavigationOrder),
            _ => query.OrderByDescending(x => x.LastModificationTime ?? x.CreationTime)
        };
    }
}
