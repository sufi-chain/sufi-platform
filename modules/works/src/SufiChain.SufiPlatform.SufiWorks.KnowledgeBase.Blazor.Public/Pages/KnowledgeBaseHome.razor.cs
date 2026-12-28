using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Categories;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.Menus.Menus;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Pages;

public partial class KnowledgeBaseHome : KnowledgeBasePublicComponentBase
{
    [Parameter] public string? Culture { get; set; }
    [Parameter] public string? ProjectKey { get; set; }
    [Parameter] public string? LanguageCode { get; set; }

    private IKBProjectAppService ProjectAppService => LazyGetRequiredService(ref _projectAppService);
    private IKBProjectAppService? _projectAppService;
    private IKBArticleAppService ArticleAppService => LazyGetRequiredService(ref _articleAppService);
    private IKBArticleAppService? _articleAppService;
    private IKBPublicCategoryAppService CategoryAppService => LazyGetRequiredService(ref _categoryAppService);
    private IKBPublicCategoryAppService? _categoryAppService;

    private KBPublicProjectDto? _project;
    private IReadOnlyList<PublicMenuItemTreeDto> _categories = Array.Empty<PublicMenuItemTreeDto>();
    private IReadOnlyList<KBPublicArticleListDto> _articles = Array.Empty<KBPublicArticleListDto>();
    private string _query = string.Empty;
    private bool _canonicalRedirect;
    private bool _emptyCatalog;
    private string EffectiveLanguage => LanguageCode ?? _project?.DefaultLanguage ?? "en";
    private string HomeTitle => LocalizedPublicText(_project?.Name, EffectiveLanguage, L["KnowledgeBase"].Value);
    private string HomeDescription => LocalizedPublicText(_project?.Description, EffectiveLanguage, HomeTitle);
    private string HomeCanonicalUrl => NavigationManager.ToAbsoluteUri(
        _project == null ? "/kb" : $"/kb/{_project.Slug}/{EffectiveLanguage}").ToString();
    private IEnumerable<string> HomeAlternateLanguages =>
        _project?.Languages.Select(language => language.LanguageCode) ?? [];
    private string HomeAlternateUrl(string language) =>
        NavigationManager.ToAbsoluteUri(_project == null ? "/kb" : $"/kb/{_project.Slug}/{language}").ToString();
    private string TextDirection => _project?.Languages.FirstOrDefault(x => x.LanguageCode == EffectiveLanguage)?.Direction == LanguageDirection.RTL ? "rtl" : "ltr";

    protected override async Task OnParametersSetAsync()
    {
        _canonicalRedirect = false;
        _emptyCatalog = false;
        try
        {
            await LoadPageAsync();
        }
        catch (EntityNotFoundException)
        {
            _project = null;
            _categories = Array.Empty<PublicMenuItemTreeDto>();
            _articles = Array.Empty<KBPublicArticleListDto>();
        }

        if (_canonicalRedirect || _project != null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(ProjectKey))
        {
            _emptyCatalog = true;
            return;
        }

        SignalPublicNotFound();
    }

    private async Task LoadPageAsync()
    {
        _project = await ResolveProjectAsync(ProjectKey);
        if (!IsVisiblePublicProject(_project))
        {
            _project = null;
            return;
        }

        // Canonicalize Guid-keyed URLs to slug-keyed URLs (include primary language when omitted).
        if (Guid.TryParse(ProjectKey, out _) && !string.IsNullOrWhiteSpace(_project!.Slug))
        {
            var languageSegment = !string.IsNullOrWhiteSpace(LanguageCode)
                ? LanguageCode
                : _project.DefaultLanguage;
            _canonicalRedirect = true;
            NavigationManager.NavigateTo(
                string.IsNullOrWhiteSpace(languageSegment)
                    ? $"/kb/{_project.Slug}"
                    : $"/kb/{_project.Slug}/{languageSegment}",
                forceLoad: true);
            return;
        }

        // Land on the requested culture, or the project primary language, when the URL omits a language segment.
        if (string.IsNullOrWhiteSpace(LanguageCode))
        {
            var languageSegment = !string.IsNullOrWhiteSpace(Culture)
                ? Culture
                : _project!.DefaultLanguage;
            if (!string.IsNullOrWhiteSpace(languageSegment))
            {
                _canonicalRedirect = true;
                NavigationManager.NavigateTo($"/kb/{_project!.Slug}/{languageSegment}", forceLoad: true);
                return;
            }
        }
        else if (!string.IsNullOrWhiteSpace(Culture))
        {
            _canonicalRedirect = true;
            NavigationManager.NavigateTo($"/kb/{_project!.Slug}/{LanguageCode}", forceLoad: true);
            return;
        }

        _categories = await CategoryAppService.GetCategoryTreeAsync(_project!.Id, EffectiveLanguage);
        var articles = await ArticleAppService.GetPublicListAsync(new GetKBArticlesInput
        {
            ProjectId = _project.Id,
            LanguageCode = EffectiveLanguage,
            MaxResultCount = 8
        });
        _articles = articles.Items;
    }

    private async Task<KBPublicProjectDto?> ResolveProjectAsync(string? key)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return await ProjectAppService.GetDefaultPublicAsync();
            }

            if (Guid.TryParse(key, out var id))
            {
                return await ProjectAppService.GetPublicAsync(id);
            }

            return await ProjectAppService.GetPublicBySlugAsync(key);
        }
        catch (EntityNotFoundException)
        {
            return null;
        }
    }

    private static bool IsVisiblePublicProject(KBPublicProjectDto? project)
    {
        return project != null && project.IsActive && project.IsKnowledgeBasePublic;
    }

    private Task SearchAsync()
    {
        if (_project != null && !string.IsNullOrWhiteSpace(_query))
        {
            NavigationManager.NavigateTo($"/kb/{_project.Slug}/{EffectiveLanguage}/search?q={Uri.EscapeDataString(_query)}");
        }
        return Task.CompletedTask;
    }

    private string BuildCategoryUrl(PublicMenuItemTreeDto category) => $"/kb/{_project!.Slug}/{EffectiveLanguage}/categories/{category.Slug}";
    private string BuildArticleUrl(KBPublicArticleListDto article) => $"/kb/{_project!.Slug}/{article.LanguageCode}/articles/{article.Slug}";

    internal static string LocalizedPublicText(string? value, string language, string fallback)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return fallback;
        }

        if (!IsRightToLeftLanguage(language) && ContainsPersian(value))
        {
            return fallback;
        }

        return value;
    }

    private static bool IsRightToLeftLanguage(string language) =>
        language.StartsWith("fa", StringComparison.OrdinalIgnoreCase)
        || language.StartsWith("ar", StringComparison.OrdinalIgnoreCase);

    private static bool ContainsPersian(string value) =>
        value.Any(character => character is >= '\u0600' and <= '\u06FF');
}
