using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using KbPublicHeading = SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.KbPublicHeading;
using KnowledgeBasePublicDisplayOptions = SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.KnowledgeBasePublicDisplayOptions;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Categories;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Feedback;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.Menus.Menus;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Pages;

public partial class KnowledgeBaseArticle : KnowledgeBasePublicComponentBase
{
    [Parameter] public string ProjectKey { get; set; } = string.Empty;
    [Parameter] public string LanguageCode { get; set; } = string.Empty;
    [Parameter] public string Slug { get; set; } = string.Empty;
    [Parameter] public int? VersionNumber { get; set; }
    [Inject] protected IJSRuntime JsRuntime { get; set; } = default!;
    [Inject] protected IServiceProvider ServiceProvider { get; set; } = default!;

    private IKBArticleAppService ArticleAppService => LazyGetRequiredService(ref _articleAppService);
    private IKBArticleAppService? _articleAppService;
    private IKBProjectAppService ProjectAppService => LazyGetRequiredService(ref _projectAppService);
    private IKBProjectAppService? _projectAppService;
    private IKBPublicCategoryAppService CategoryAppService => LazyGetRequiredService(ref _categoryAppService);
    private IKBPublicCategoryAppService? _categoryAppService;
    private IKBArticleFeedbackAppService FeedbackAppService => LazyGetRequiredService(ref _feedbackAppService);
    private IKBArticleFeedbackAppService? _feedbackAppService;

    private KBPublicProjectDto? _project;
    private Guid ProjectId { get; set; }
    private KBPublicArticleDto? _article;
    private PublicMenuItemDto? _category;
    private IReadOnlyList<PublicMenuItemTreeDto> _categories = Array.Empty<PublicMenuItemTreeDto>();
    private IReadOnlyList<KBPublicArticleListDto> _relatedArticles = Array.Empty<KBPublicArticleListDto>();
    private KBPublicArticleListDto? _previousArticle;
    private KBPublicArticleListDto? _nextArticle;
    private bool? _feedback;
    private bool _feedbackPending;
    private string? _visitorId;
    private bool VoteLocked => _feedback.HasValue || _feedbackPending;
    private bool _isFallbackLanguage;
    private bool _versionNotFound;
    private IReadOnlyList<KbPublicHeading> _headings = Array.Empty<KbPublicHeading>();
    private bool _canonicalRedirect;
    private string EffectiveLanguageCode => _article?.LanguageCode ?? LanguageCode;
    private string TextDirection => _project?.Languages.FirstOrDefault(x => x.LanguageCode == EffectiveLanguageCode)?.Direction == LanguageDirection.RTL ? "rtl" : "ltr";
    private int ReadingMinutes => Math.Max(1, GetReadableText(_article).Split(' ', StringSplitOptions.RemoveEmptyEntries).Length / 220);
    private string PageTitleText => _article == null
        ? L["KnowledgeBase"]
        : $"{_article.Title} - {KnowledgeBaseHome.LocalizedPublicText(_project?.Name, EffectiveLanguageCode, L["KnowledgeBase"].Value)}";
    private string MetaDescription => _article == null
        ? string.Empty
        : KnowledgeBaseHome.LocalizedPublicText(BuildMetaDescription(GetReadableText(_article)), EffectiveLanguageCode, _article.Title);
    private IEnumerable<KBPublicArticleLanguageDto> ArticleAlternateLanguages =>
        _article?.Languages.Count > 0
            ? _article.Languages
            : string.IsNullOrWhiteSpace(LanguageCode)
                ? []
                : [new KBPublicArticleLanguageDto { LanguageCode = LanguageCode, Slug = Slug }];
    private string ArticleAlternateUrl(KBPublicArticleLanguageDto language) =>
        NavigationManager.ToAbsoluteUri($"/kb/{_project?.Slug ?? ProjectKey}/{language.LanguageCode}/articles/{language.Slug}").ToString();
    private string CanonicalUrl => $"/kb/{_project?.Slug}/{LanguageCode}/articles/{Slug}";
    private string AbsoluteCanonicalUrl => NavigationManager.ToAbsoluteUri(CanonicalUrl).ToString();

    protected override async Task OnParametersSetAsync()
    {
        _canonicalRedirect = false;
        _versionNotFound = false;
        try
        {
            await LoadPageAsync();
        }
        catch (EntityNotFoundException)
        {
            _project = null;
            _article = null;
            _relatedArticles = Array.Empty<KBPublicArticleListDto>();
        }

        if (!_canonicalRedirect && (_project == null || _article == null))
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
            _article = null;
            return;
        }

        ProjectId = _project!.Id;

        // Canonicalize Guid-keyed URLs to slug-keyed URLs.
        if (Guid.TryParse(ProjectKey, out _) && !string.IsNullOrWhiteSpace(_project.Slug))
        {
            _canonicalRedirect = true;
            var versionSuffix = VersionNumber.HasValue ? $"/v/{VersionNumber.Value}" : string.Empty;
            NavigationManager.NavigateTo($"/kb/{_project.Slug}/{LanguageCode}/articles/{Slug}{versionSuffix}");
            return;
        }

        try
        {
            _isFallbackLanguage = false;
            _versionNotFound = false;
            if (VersionNumber.HasValue)
            {
                _article = await GetPublishedVersionOrNullAsync(VersionNumber.Value);
                if (_article == null)
                {
                    _versionNotFound = true;
                    return;
                }
            }
            else
            {
                _article = await GetArticleOrFallbackAsync(LanguageCode);
                if (_article == null)
                {
                    return;
                }
            }

            _categories = await CategoryAppService.GetCategoryTreeAsync(ProjectId, EffectiveLanguageCode);
            _category = Flatten(_categories).FirstOrDefault(x => x.Id == _article.CategoryId);
            if (!VersionNumber.HasValue)
            {
                await ArticleAppService.IncrementViewCountAsync(_article.Id);
            }
            _headings = ContentConverter.GetReaderHeadings(_article.Content, HideAiContext);
            await LoadRelatedAsync();
        }
        catch
        {
            _article = null;
            _headings = Array.Empty<KbPublicHeading>();
        }
    }

    private async Task LoadRelatedAsync()
    {
        _relatedArticles = Array.Empty<KBPublicArticleListDto>();
        _previousArticle = null;
        _nextArticle = null;
        if (_article == null)
        {
            return;
        }

        try
        {
            var related = await ArticleAppService.GetRelatedPublicAsync(
                ProjectId,
                _article.Id,
                _article.CategoryId,
                EffectiveLanguageCode);
            _relatedArticles = related.Items.ToList();
            var current = new KBPublicArticleListDto
            {
                Id = _article.Id,
                ProjectId = _article.ProjectId,
                CategoryId = _article.CategoryId,
                Title = _article.Title,
                Slug = _article.Slug,
                LanguageCode = _article.LanguageCode,
                CreationTime = _article.CreationTime
            };
            var sequence = _relatedArticles
                .Append(current)
                .OrderBy(item => item.CreationTime)
                .ThenBy(item => item.Id)
                .ToList();
            var currentIndex = sequence.FindIndex(item => item.Id == _article.Id);
            _previousArticle = currentIndex > 0 ? sequence[currentIndex - 1] : null;
            _nextArticle = currentIndex >= 0 && currentIndex < sequence.Count - 1
                ? sequence[currentIndex + 1]
                : null;
        }
        catch
        {
            _relatedArticles = Array.Empty<KBPublicArticleListDto>();
            _previousArticle = null;
            _nextArticle = null;
        }
    }

    private KBArticleContentConverter ContentConverter => LazyGetRequiredService(ref _contentConverter);
    private KBArticleContentConverter? _contentConverter;
    private bool HideAiContext =>
        ServiceProvider.GetService<KnowledgeBasePublicDisplayOptions>()?.HideAiContextSection ?? true;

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

    private async Task<KBPublicArticleDto?> GetPublishedVersionOrNullAsync(int versionNumber)
    {
        try
        {
            return await ArticleAppService.GetPublishedVersionAsync(ProjectId, LanguageCode, Slug, versionNumber);
        }
        catch (EntityNotFoundException)
        {
            return null;
        }
    }

    private async Task<KBPublicArticleDto?> GetArticleOrFallbackAsync(string languageCode)
    {
        try
        {
            return await ArticleAppService.GetBySlugAsync(ProjectId, languageCode, Slug);
        }
        catch
        {
            if (_project == null || string.Equals(languageCode, _project.DefaultLanguage, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            _isFallbackLanguage = true;
            try
            {
                return await ArticleAppService.GetBySlugAsync(ProjectId, _project.DefaultLanguage, Slug);
            }
            catch
            {
                return null;
            }
        }
    }

    private async Task CopyLinkAsync()
    {
        await JsRuntime.InvokeVoidAsync("navigator.clipboard.writeText", NavigationManager.Uri);
    }

    private async Task SetFeedbackAsync(bool helpful)
    {
        if (_article == null || VoteLocked)
        {
            return;
        }

        _feedbackPending = true;
        try
        {
            var result = await FeedbackAppService.CreateAsync(new CreateKBArticleFeedbackDto
            {
                ProjectId = ProjectId,
                ArticleId = _article.Id,
                LanguageCode = LanguageCode,
                Helpful = helpful,
                VisitorId = await VisitorIdAsync()
            });
            _feedback = result.Helpful;
        }
        finally
        {
            _feedbackPending = false;
        }
    }

    private async Task<string> VisitorIdAsync()
    {
        if (!string.IsNullOrWhiteSpace(_visitorId))
        {
            return _visitorId;
        }

        try
        {
            var existing = await JsRuntime.InvokeAsync<string?>("localStorage.getItem", "sufi-kb-visitor");
            if (!string.IsNullOrWhiteSpace(existing))
            {
                _visitorId = existing;
                return existing;
            }

            var created = Guid.NewGuid().ToString("N");
            await JsRuntime.InvokeVoidAsync("localStorage.setItem", "sufi-kb-visitor", created);
            _visitorId = created;
            return created;
        }
        catch (Exception)
        {
            _visitorId ??= Guid.NewGuid().ToString("N");
            return _visitorId;
        }
    }

    private string BuildArticleUrl(KBPublicArticleListDto article) => $"/kb/{_project!.Slug}/{article.LanguageCode}/articles/{article.Slug}";

    private static string BuildMetaDescription(string content) =>
        KbPublicMetaDescription.FromContent(content);

    private static string GetReadableText(KBPublicArticleDto? article)
    {
        if (article == null)
        {
            return string.Empty;
        }

        return article.Content;
    }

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
