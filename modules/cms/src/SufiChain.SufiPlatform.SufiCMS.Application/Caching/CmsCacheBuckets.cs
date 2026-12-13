namespace SufiChain.SufiPlatform.SufiCMS.Caching;

public static class CMSCacheBuckets
{
    public const string Site = "site";
    public const string Pages = "pages";
    public const string Posts = "posts";
    public const string Navigation = "navigation";
    public const string Sitemap = "sitemap";
    public const string Seo = "seo";
    public const string Robots = "robots";
    public const string Tags = "tags";

    public static string Page(Guid pageId) => $"page:{pageId:N}";
    public static string Engagement(Guid pageId) => $"engagement:{pageId:N}";
    public static string Redirect(string route) => $"redirect:{NormalizeRoute(route)}";

    /// <summary>Buckets touched when a page or post is published, unpublished or deleted.</summary>
    public static List<string> ForPageChange(Guid pageId, PageKind kind)
    {
        var buckets = new List<string> { Page(pageId), Pages, Sitemap, Navigation, Tags };
        if (kind == PageKind.Post)
        {
            buckets.Add(Posts);
        }

        if (kind is PageKind.Partial or PageKind.Template)
        {
            // Partials and templates are embedded in every page that references them.
            buckets.Add(Site);
        }

        return buckets;
    }

    private static string NormalizeRoute(string route) => string.IsNullOrWhiteSpace(route) ? "/" : route.Trim().TrimStart('/').ToLowerInvariant();
}
