using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Categories;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.Menus.Menus;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Pages;

public partial class KnowledgeBaseCategory : KnowledgeBasePublicComponentBase
{
    [Parameter] public string ProjectKey { get; set; } = string.Empty;
    [Parameter] public string LanguageCode { get; set; } = string.Empty;
    [Parameter] public string CategorySlug { get; set; } = string.Empty;

    private IKBProjectAppService ProjectAppService => LazyGetRequiredService(ref _projectAppService);
    private IKBProjectAppService? _projectAppService;
    private IKBArticleAppService ArticleAppService => LazyGetRequiredService(ref _articleAppService);
    private IKBArticleAppService? _articleAppService;
    private IKBPublicCategoryAppService CategoryAppService => LazyGetRequiredService(ref _categoryAppService);
    private IKBPublicCategoryAppService? _categoryAppService;

    private KBPublicProjectDto? _project;
    private Guid ProjectId { get; set; }
    private PublicMenuItemDto? _category;
    private IReadOnlyList<KBPublicArticleListDto> _articles = Array.Empty<KBPublicArticleListDto>();
    private bool _canonicalRedirect;
    private string TextDirection => _project?.Languages.FirstOrDefault(x => x.LanguageCode == LanguageCode)?.Direction == LanguageDirection.RTL ? "rtl" : "ltr";
    private string CategoryTitle => _category == null ? L["KnowledgeBase"].Value : $"{_category.DisplayName} - {_project?.Name}";

    protected override async Task OnParametersSetAsync()
    {
        _canonicalRedirect = false;
        try
        {
            await LoadPageAsync();
        }
        catch (EntityNotFoundException)
        {
            _project = null;
            _category = null;
            _articles = Array.Empty<KBPublicArticleListDto>();
        }

        if (!_canonicalRedirect && (_project == null || _category == null))
        {
            SignalPublicNotFound();
        }
    }

    private async Task LoadPageAsync()
    {
        _project = await ResolveProjectAsync(ProjectKey);
        if (!IsVisiblePublicProject(_project))
        {
            _project = null;
            _category = null;
            return;
        }

        ProjectId = _project!.Id;

        // Canonicalize Guid-keyed URLs to slug-keyed URLs.
        if (Guid.TryParse(ProjectKey, out _) && !string.IsNullOrWhiteSpace(_project.Slug))
        {
            _canonicalRedirect = true;
            NavigationManager.NavigateTo($"/kb/{_project.Slug}/{LanguageCode}/categories/{CategorySlug}");
            return;
        }

        var tree = await CategoryAppService.GetCategoryTreeAsync(ProjectId, LanguageCode);
        _category = Flatten(tree).FirstOrDefault(item =>
            string.Equals(item.Slug, CategorySlug, StringComparison.OrdinalIgnoreCase));
        if (_category == null)
        {
            return;
        }

        var result = await ArticleAppService.GetPublicListAsync(new GetKBArticlesInput
        {
            ProjectId = ProjectId,
            CategoryId = _category.Id,
            LanguageCode = LanguageCode,
            MaxResultCount = 50
        });
        _articles = result.Items;
    }

    private async Task<KBPublicProjectDto?> ResolveProjectAsync(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return null;
        }

        try
        {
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

    private string BuildArticleUrl(KBPublicArticleListDto article) => $"/kb/{_project!.Slug}/{article.LanguageCode}/articles/{article.Slug}";

    private static IEnumerable<PublicMenuItemTreeDto> Flatten(IEnumerable<PublicMenuItemTreeDto> items)
    {
        foreach (var item in items)
        {
            yield return item;
            foreach (var child in Flatten(item.Children))
            {
                yield return child;
            }
        }
    }
}
