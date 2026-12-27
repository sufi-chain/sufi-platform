namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Search;

public static class KBSearchCacheKeys
{
    public const string Prefix = "kb";

    public static string PublicArticle(Guid? tenantId, Guid projectId, string languageCode, string slug)
    {
        return $"{Prefix}:article:public:{Tenant(tenantId)}:{projectId:N}:{Normalize(languageCode)}:{Normalize(slug)}";
    }

    public static string CategoryNavigation(Guid? tenantId, Guid projectId, string languageCode)
    {
        return $"{Prefix}:category-nav:{Tenant(tenantId)}:{projectId:N}:{Normalize(languageCode)}";
    }

    public static string PopularArticles(Guid? tenantId, Guid projectId, string languageCode)
    {
        return $"{Prefix}:popular:{Tenant(tenantId)}:{projectId:N}:{Normalize(languageCode)}";
    }

    public static string RecentArticles(Guid? tenantId, Guid projectId, string languageCode)
    {
        return $"{Prefix}:recent:{Tenant(tenantId)}:{projectId:N}:{Normalize(languageCode)}";
    }

    public static string Search(Guid? tenantId, KBSearchInput input)
    {
        var tags = input.Tags.Count == 0 ? "none" : string.Join(',', input.Tags.Select(Normalize).OrderBy(x => x));
        return $"{Prefix}:search:{Tenant(tenantId)}:{input.ProjectId?.ToString("N") ?? "all"}:{Normalize(input.LanguageCode)}:{input.CategoryId?.ToString("N") ?? "all"}:{Normalize(input.Status?.ToString())}:{Normalize(input.Visibility?.ToString())}:{input.PublicOnly}:{input.SkipCount}:{input.MaxResultCount}:{Normalize(input.Sorting)}:{tags}:{Normalize(input.Query)}";
    }

    public static IReadOnlyList<string> ArticleInvalidationKeys(Guid? tenantId, Guid projectId, string languageCode, string slug)
    {
        return new[]
        {
            PublicArticle(tenantId, projectId, languageCode, slug),
            CategoryNavigation(tenantId, projectId, languageCode),
            PopularArticles(tenantId, projectId, languageCode),
            RecentArticles(tenantId, projectId, languageCode)
        };
    }

    private static string Tenant(Guid? tenantId)
    {
        return tenantId?.ToString("N") ?? "host";
    }

    private static string Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? "none" : value.Trim().ToLowerInvariant().Replace(' ', '-');
    }
}
