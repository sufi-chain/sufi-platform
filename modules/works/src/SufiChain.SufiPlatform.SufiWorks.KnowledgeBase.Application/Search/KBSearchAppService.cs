using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.Distributed;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Permissions;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Menus.Menus;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.Knowledge;
using Volo.Abp.Authorization;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Search;

public class KBSearchAppService : SufiApplicationService, IKBSearchAppService, IKBSearchService
{
    private readonly IKBArticleRepository _articleRepository;
    private readonly IHelpDeskProjectRepository _projectRepository;
    private readonly IDistributedCache _distributedCache;
    private readonly IMenuItemRepository? _menuItems;
    private readonly MenuBusinessLocalizationService? _menuLabels;

    public KBSearchAppService(
        IKBArticleRepository articleRepository,
        IHelpDeskProjectRepository projectRepository,
        IDistributedCache distributedCache,
        IMenuItemRepository? menuItems = null,
        MenuBusinessLocalizationService? menuLabels = null)
    {
        _articleRepository = articleRepository;
        _projectRepository = projectRepository;
        _distributedCache = distributedCache;
        _menuItems = menuItems;
        _menuLabels = menuLabels;
    }

    [AllowAnonymous]
    public virtual async Task<PagedResultDto<KBSearchResultDto>> SearchAsync(KBSearchInput input)
    {
        return await SearchAsync(input, CancellationToken.None);
    }

    [AllowAnonymous]
    public virtual async Task<KBSearchResponseDto> SearchWithFacetsAsync(KBSearchInput input)
    {
        return await SearchWithFacetsAsync(input, CancellationToken.None);
    }

    [Authorize(KnowledgeBasePermissions.Articles.Index)]
    public virtual async Task ReindexAsync(KBSearchInput input)
    {
        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider);
        if (input.ProjectId.HasValue)
        {
            scope.Ensure(input.ProjectId);
        }
        else if (!scope.IsUnrestricted)
        {
            throw new AbpAuthorizationException(HelpDeskErrorCodes.ProjectAccessDenied, HelpDeskErrorCodes.ProjectAccessDenied);
        }

        await RemoveSearchCacheAsync(input);
    }

    public virtual async Task<PagedResultDto<KBSearchResultDto>> SearchAsync(KBSearchInput input, CancellationToken cancellationToken = default)
    {
        var response = await SearchWithFacetsAsync(input, cancellationToken);
        return new PagedResultDto<KBSearchResultDto>(response.TotalCount, response.Items);
    }

    public virtual async Task<KBSearchResponseDto> SearchWithFacetsAsync(KBSearchInput input, CancellationToken cancellationToken = default)
    {
        await EnforcePublicSearchForAnonymousAsync(input);
        NormalizeInput(input);
        var cacheKey = KBSearchCacheKeys.Search(CurrentTenant.Id, input);
        var cacheMarker = await _distributedCache.GetStringAsync(cacheKey, cancellationToken);
        if (!string.IsNullOrWhiteSpace(cacheMarker))
        {
            var cachedResponse = await BuildSearchResponseAsync(input, cancellationToken);
            cachedResponse.ServedFromCache = true;
            return cachedResponse;
        }

        var response = await BuildSearchResponseAsync(input, cancellationToken);
        await _distributedCache.SetStringAsync(
            cacheKey,
            Clock.Now.ToString("O"),
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
            },
            cancellationToken);

        return response;
    }

    protected virtual async Task<KBSearchResponseDto> BuildSearchResponseAsync(KBSearchInput input, CancellationToken cancellationToken)
    {
        var articles = await _articleRepository.GetListWithTranslationsAsync(cancellationToken);
        IReadOnlyDictionary<Guid, HelpDeskProject>? publicProjects = null;
        if (input.PublicOnly)
        {
            publicProjects = await GetPublicProjectsAsync(cancellationToken);
        }

        var filtered = ApplyFilters(articles.AsEnumerable(), input, publicProjects).ToList();
        if (!input.PublicOnly)
        {
            var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider, cancellationToken);
            if (input.ProjectId.HasValue)
            {
                scope.Ensure(input.ProjectId);
            }

            filtered = filtered.WhereAllowed(scope, article => article.ProjectId).ToList();
        }
        var sorted = ApplySorting(filtered, input.Sorting).ToList();
        var totalCount = sorted.LongCount();
        var items = sorted
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount)
            .Select(x => MapToResultDto(x, input, ProjectFor(x, input, publicProjects)))
            .ToList();

        return new KBSearchResponseDto
        {
            TotalCount = totalCount,
            Items = items,
            Facets = input.IncludeFacets
                ? await BuildFacetsAsync(filtered, input, publicProjects, cancellationToken)
                : Array.Empty<KBSearchFacetDto>(),
            Suggestions = BuildSuggestions(input, filtered, totalCount, publicProjects),
            ServedFromCache = false
        };
    }

    protected virtual IEnumerable<KBArticle> ApplyFilters(
        IEnumerable<KBArticle> query,
        KBSearchInput input,
        IReadOnlyDictionary<Guid, HelpDeskProject>? publicProjects)
    {
        if (input.PublicOnly)
        {
            var projects = publicProjects ?? new Dictionary<Guid, HelpDeskProject>();
            query = query.Where(article =>
                projects.TryGetValue(article.ProjectId, out var project)
                && KnowledgeBasePublicVisibility.IsArticlePubliclyVisible(project, article, input.LanguageCode));
        }
        else
        {
            if (input.Status.HasValue)
            {
                query = query.Where(x => x.Status == input.Status.Value);
            }

            if (input.Visibility.HasValue)
            {
                query = query.Where(x => x.Visibility == input.Visibility.Value);
            }
        }

        if (input.ProjectId.HasValue)
        {
            query = query.Where(x => x.ProjectId == input.ProjectId.Value);
        }

        if (input.CategoryId.HasValue)
        {
            query = query.Where(x => x.CategoryId == input.CategoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(input.LanguageCode))
        {
            query = query.Where(x => x.Translations.Any(t => string.Equals(t.LanguageCode, input.LanguageCode, StringComparison.OrdinalIgnoreCase)));
        }

        if (!string.IsNullOrWhiteSpace(input.Query))
        {
            var normalizedQuery = PersianTextNormalizer.NormalizeForSearch(input.Query);
            if (normalizedQuery.Length == 0)
            {
                return query;
            }

            query = query.Where(x =>
                SelectTranslations(x, input.LanguageCode, ProjectFor(x, input, publicProjects)).Any(t =>
                    ContainsForSearch(t.Title, normalizedQuery) ||
                    ContainsForSearch(t.Slug, normalizedQuery) ||
                    ContainsForSearch(t.Content, normalizedQuery)));
        }

        return query;
    }

    protected virtual IEnumerable<KBArticleTranslation> SelectTranslations(
        KBArticle article,
        string? languageCode,
        HelpDeskProject? offeredBy = null)
    {
        IEnumerable<KBArticleTranslation> translations = article.Translations;
        if (offeredBy != null)
        {
            translations = translations.Where(translation =>
                KnowledgeBasePublicVisibility.OffersLanguage(offeredBy, translation.LanguageCode));
        }

        if (string.IsNullOrWhiteSpace(languageCode))
        {
            return translations;
        }

        return translations.Where(translation =>
            string.Equals(translation.LanguageCode, languageCode, StringComparison.OrdinalIgnoreCase));
    }

    protected virtual bool ContainsForSearch(string? value, string normalizedQuery)
    {
        return PersianTextNormalizer.NormalizeForSearch(value)
            .Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase);
    }

    protected virtual IEnumerable<KBArticle> ApplySorting(IEnumerable<KBArticle> query, string? sorting)
    {
        return sorting?.Trim().ToLowerInvariant() switch
        {
            "title" => query.OrderBy(x => x.GetPreferredTranslation().Title),
            "title desc" => query.OrderByDescending(x => x.GetPreferredTranslation().Title),
            "views" => query.OrderBy(x => x.ViewCount),
            "views desc" => query.OrderByDescending(x => x.ViewCount),
            "creationtime" => query.OrderBy(x => x.CreationTime),
            "creationtime desc" => query.OrderByDescending(x => x.CreationTime),
            _ => query.OrderByDescending(x => x.LastModificationTime ?? x.CreationTime)
        };
    }

    protected virtual KBSearchResultDto MapToResultDto(KBArticle article, KBSearchInput input, HelpDeskProject? project)
    {
        var translation = SelectResultTranslation(article, input, project);
        var query = input.Query;
        var snippet = BuildSnippet(translation.Content, query);
        return new KBSearchResultDto
        {
            ArticleId = article.Id,
            ProjectId = article.ProjectId,
            CategoryId = article.CategoryId,
            LanguageCode = translation.LanguageCode,
            Title = translation.Title,
            Slug = translation.Slug,
            Snippet = snippet,
            HighlightedTitle = HighlightPlain(translation.Title, query),
            HighlightedSnippet = snippet,
            ViewCount = article.ViewCount,
            LastModificationTime = article.LastModificationTime,
            CreationTime = article.CreationTime
        };
    }

    protected virtual KBArticleTranslation SelectResultTranslation(
        KBArticle article,
        KBSearchInput input,
        HelpDeskProject? project)
    {
        var candidates = SelectTranslations(article, input.LanguageCode, project).ToList();
        if (candidates.Count == 0)
        {
            if (project != null)
            {
                var offered = article.Translations
                    .Where(translation => KnowledgeBasePublicVisibility.OffersLanguage(project, translation.LanguageCode))
                    .ToList();
                if (offered.Count > 0)
                {
                    return offered[0];
                }
            }

            return article.GetPreferredTranslation();
        }

        if (!string.IsNullOrWhiteSpace(input.Query))
        {
            var normalizedQuery = PersianTextNormalizer.NormalizeForSearch(input.Query);
            var match = candidates.FirstOrDefault(t =>
                ContainsForSearch(t.Title, normalizedQuery) ||
                ContainsForSearch(t.Slug, normalizedQuery) ||
                ContainsForSearch(t.Content, normalizedQuery));
            if (match != null)
            {
                return match;
            }
        }

        return candidates[0];
    }

    protected virtual async Task<IReadOnlyList<KBSearchFacetDto>> BuildFacetsAsync(
        IReadOnlyList<KBArticle> articles,
        KBSearchInput input,
        IReadOnlyDictionary<Guid, HelpDeskProject>? publicProjects,
        CancellationToken cancellationToken)
    {
        var categoryNames = await CategoryNamesAsync(articles, input.LanguageCode, cancellationToken);
        var facets = BuildFacets(articles, input, publicProjects);
        var category = facets.FirstOrDefault(facet => facet.Name == "category");
        if (category == null)
        {
            return facets;
        }

        foreach (var value in category.Values)
        {
            if (Guid.TryParse(value.Value, out var categoryId) &&
                categoryNames.TryGetValue(categoryId, out var name) &&
                !string.IsNullOrWhiteSpace(name))
            {
                value.DisplayName = name;
            }
        }

        return facets;
    }

    protected virtual async Task<Dictionary<Guid, string>> CategoryNamesAsync(
        IReadOnlyList<KBArticle> articles,
        string? languageCode,
        CancellationToken cancellationToken)
    {
        var names = new Dictionary<Guid, string>();
        if (_menuItems == null)
        {
            return names;
        }

        foreach (var categoryId in articles.Select(article => article.CategoryId).Distinct())
        {
            var item = await _menuItems.FindAsync(categoryId, cancellationToken: cancellationToken);
            if (item == null || string.IsNullOrWhiteSpace(item.DisplayName))
            {
                continue;
            }

            var resolved = _menuLabels?.ResolveMenuItemDisplayName(
                item.DisplayName,
                KnowledgeBaseConsts.CategoryMenuContextType,
                item.Name,
                languageCode,
                null);
            names[categoryId] = string.IsNullOrWhiteSpace(resolved) ? item.DisplayName : resolved;
        }

        return names;
    }

    protected virtual IReadOnlyList<KBSearchFacetDto> BuildFacets(
        IReadOnlyList<KBArticle> articles,
        KBSearchInput input,
        IReadOnlyDictionary<Guid, HelpDeskProject>? publicProjects)
    {
        return new[]
        {
            new KBSearchFacetDto
            {
                Name = "language",
                Values = articles
                    .SelectMany(article => FacetLanguages(article, input, publicProjects))
                    .GroupBy(x => x)
                    .Select(x => new KBSearchFacetValueDto { Value = x.Key, DisplayName = x.Key, Count = x.LongCount() })
                    .OrderByDescending(x => x.Count)
                    .ToList()
            },
            new KBSearchFacetDto
            {
                Name = "category",
                Values = articles
                    .GroupBy(x => x.CategoryId)
                    .Select(x => new KBSearchFacetValueDto { Value = x.Key.ToString(), Count = x.LongCount() })
                    .OrderByDescending(x => x.Count)
                    .ToList()
            },
            new KBSearchFacetDto
            {
                Name = "status",
                Values = articles
                    .GroupBy(x => x.Status.ToString())
                    .Select(x => new KBSearchFacetValueDto { Value = x.Key, DisplayName = x.Key, Count = x.LongCount() })
                    .OrderByDescending(x => x.Count)
                    .ToList()
            }
        };
    }

    protected virtual IReadOnlyList<string> BuildSuggestions(
        KBSearchInput input,
        IReadOnlyList<KBArticle> filtered,
        long totalCount,
        IReadOnlyDictionary<Guid, HelpDeskProject>? publicProjects)
    {
        if (totalCount > 0 || string.IsNullOrWhiteSpace(input.Query))
        {
            return Array.Empty<string>();
        }

        return filtered
            .Select(article => SuggestionTitle(article, publicProjects))
            .Where(x => !string.Equals(x, input.Query, StringComparison.OrdinalIgnoreCase))
            .Take(3)
            .ToList();
    }

    protected virtual string? BuildSnippet(string content, string query)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return null;
        }

        var rendered = new KBArticleContentConverter().RenderForReaders(content);
        var snippet = KbPublicHtml.Snippet(rendered, query);
        return string.IsNullOrWhiteSpace(snippet) ? null : snippet;
    }

    protected virtual string? HighlightPlain(string? value, string query)
    {
        if (string.IsNullOrWhiteSpace(value) || string.IsNullOrWhiteSpace(query))
        {
            return value;
        }

        var encoded = WebUtility.HtmlEncode(value);
        return KbPublicHtml.Highlight(encoded, WebUtility.HtmlEncode(query));
    }

    protected virtual HelpDeskProject? ProjectFor(
        KBArticle article,
        KBSearchInput input,
        IReadOnlyDictionary<Guid, HelpDeskProject>? publicProjects)
    {
        if (!input.PublicOnly || publicProjects == null)
        {
            return null;
        }

        return publicProjects.TryGetValue(article.ProjectId, out var project) ? project : null;
    }

    protected virtual IEnumerable<string> FacetLanguages(
        KBArticle article,
        KBSearchInput input,
        IReadOnlyDictionary<Guid, HelpDeskProject>? publicProjects)
    {
        var project = ProjectFor(article, input, publicProjects);
        if (project == null)
        {
            return article.Translations.Select(translation => translation.LanguageCode);
        }

        return article.Translations
            .Select(translation => translation.LanguageCode)
            .Where(languageCode => KnowledgeBasePublicVisibility.OffersLanguage(project, languageCode));
    }

    protected virtual string SuggestionTitle(
        KBArticle article,
        IReadOnlyDictionary<Guid, HelpDeskProject>? publicProjects)
    {
        if (publicProjects != null && publicProjects.TryGetValue(article.ProjectId, out var project))
        {
            var offered = article.Translations.FirstOrDefault(translation =>
                KnowledgeBasePublicVisibility.OffersLanguage(project, translation.LanguageCode));
            if (offered != null)
            {
                return offered.Title;
            }
        }

        return article.GetPreferredTranslation().Title;
    }

    protected virtual async Task EnforcePublicSearchForAnonymousAsync(KBSearchInput input)
    {
        if (input.PublicOnly || await HasArticleReadPermissionAsync())
        {
            return;
        }

        input.PublicOnly = true;
        input.Status = null;
        input.Visibility = null;
    }

    protected virtual async Task<bool> HasArticleReadPermissionAsync()
    {
        try
        {
            var currentUser = LazyServiceProvider.LazyGetService<ICurrentUser>();
            var authorization = LazyServiceProvider.LazyGetService<IAuthorizationService>();
            if (currentUser?.IsAuthenticated != true || authorization == null)
            {
                return false;
            }

            return await authorization.IsGrantedAsync(KnowledgeBasePermissions.Articles.Default);
        }
        catch (Exception)
        {
            return false;
        }
    }

    protected virtual async Task<IReadOnlyDictionary<Guid, HelpDeskProject>> GetPublicProjectsAsync(CancellationToken cancellationToken)
    {
        var projects = await _projectRepository.GetListAsync(cancellationToken: cancellationToken);
        return (projects ?? [])
            .Where(project => project.IsPublicKnowledgeBase())
            .ToDictionary(project => project.Id);
    }

    protected virtual void NormalizeInput(KBSearchInput input)
    {
        input.Query = input.Query?.Trim() ?? string.Empty;
        input.LanguageCode = input.LanguageCode?.Trim();
        input.MaxResultCount = Math.Clamp(input.MaxResultCount <= 0 ? 20 : input.MaxResultCount, 1, 100);
    }

    protected virtual async Task RemoveSearchCacheAsync(KBSearchInput input)
    {
        await _distributedCache.RemoveAsync(KBSearchCacheKeys.Search(CurrentTenant.Id, input));
    }
}
