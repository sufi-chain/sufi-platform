using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.AI;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Pages.Indexing;

public partial class IndexingStatus : KnowledgeBaseComponentBase
{
    private static class LoadingKeys
    {
        public const string Load = "load";
        public const string Reindex = "reindex";
        public const string Bulk = "bulk";
        public const string Smoke = "smoke";
    }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;

    private IKBProjectAppService ProjectAppService => LazyGetRequiredService(ref _projectAppService);
    private IKBProjectAppService? _projectAppService;
    private IKBArticleAppService ArticleAppService => LazyGetRequiredService(ref _articleAppService);
    private IKBArticleAppService? _articleAppService;
    private IKBArticleIndexingStatusAppService IndexingStatusAppService => LazyGetRequiredService(ref _indexingStatusAppService);
    private IKBArticleIndexingStatusAppService? _indexingStatusAppService;
    private IKBRagSmokeTestAppService RagSmokeTestAppService => LazyGetRequiredService(ref _ragSmokeTestAppService);
    private IKBRagSmokeTestAppService? _ragSmokeTestAppService;

    private IReadOnlyList<KBProjectListDto> _projects = Array.Empty<KBProjectListDto>();
    private IReadOnlyList<KBArticleListDto> _articles = Array.Empty<KBArticleListDto>();
    private Dictionary<Guid, KBArticleIndexingStatusDto> _indexingStatuses = new();
    private KBProjectDto? _selectedProject;
    private KBFeatureReadinessSmokeTestDto? _smokeResult;
    private bool _isRagAvailable = true;
    private string? _ragConfigurationMessage;
    private string _projectId = string.Empty;
    private string _languageCode = string.Empty;
    private string _status = ArticleStatus.Published.ToString();

    private bool HasProjectSelected => !string.IsNullOrWhiteSpace(_projectId);

    private string? RetiredModelWarning =>
        _indexingStatuses.Values
            .Select(status => status.IndexingError)
            .FirstOrDefault(error =>
                !string.IsNullOrWhiteSpace(error) &&
                error.Contains("was retired by the provider", StringComparison.OrdinalIgnoreCase));

    private bool HasActiveFilters =>
        !string.IsNullOrWhiteSpace(_projectId) ||
        !string.IsNullOrWhiteSpace(_languageCode) ||
        _status != ArticleStatus.Published.ToString();

    private IReadOnlyList<string> LanguageFilterOptions => GetLanguageFilterOptions();

    private bool SelectedProjectHasRagWorkspace =>
        _selectedProject?.AiWorkspaceAssignments.Any(x =>
            x.Purpose == HelpDeskAiWorkspacePurpose.RagIndexing && x.HooshvareId != Guid.Empty) == true;

    private bool AnyArticleCanIndex =>
        _isRagAvailable &&
        _articles.Any(CanIndexArticle);

    protected override async Task OnInitializedAsync()
    {
        PageLayout.Title = L["KnowledgeBase:IndexingStatus"];
        await LoadProjectsAsync();
        await LoadArticlesAsync();
    }

    private async Task LoadProjectsAsync()
    {
        var result = await ProjectAppService.GetListAsync(new GetKBProjectsInput { MaxResultCount = 100, IsActive = true });
        _projects = result.Items;
    }

    private async Task LoadArticlesAsync()
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            await LoadSelectedProjectAsync();
            var result = await ArticleAppService.GetListAsync(new GetKBArticlesInput
            {
                ProjectId = TryParseGuid(_projectId),
                LanguageCode = string.IsNullOrWhiteSpace(_languageCode) ? null : _languageCode,
                Status = TryParseEnum<ArticleStatus>(_status),
                MaxResultCount = 100
            });
            _articles = result.Items;

            var indexingStatuses = _articles.Any()
                ? await IndexingStatusAppService.GetListAsync(new GetKBArticleIndexingStatusInput { ArticleIds = _articles.Select(x => x.Id).ToList() })
                : [];

            _indexingStatuses = indexingStatuses.ToDictionary(x => x.ArticleId);
            var status = indexingStatuses.FirstOrDefault();
            _isRagAvailable = status?.IsRagAvailable ?? true;
            _ragConfigurationMessage = status?.RagConfigurationMessage;
        }, LoadingKeys.Load);
    }

    private async Task ReindexArticleAsync(Guid articleId)
    {
        if (!CanIndexArticleById(articleId))
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await IndexingStatusAppService.RetryAsync(articleId);
            await LoadArticlesAsync();
        }, $"{LoadingKeys.Reindex}-{articleId}");
    }

    private async Task BulkReindexAsync()
    {
        if (!AnyArticleCanIndex)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            foreach (var article in _articles.Where(CanIndexArticle))
            {
                await IndexingStatusAppService.RetryAsync(article.Id);
            }
            await LoadArticlesAsync();
        }, LoadingKeys.Bulk);
    }

    private async Task SmokeTestAsync(KBArticleListDto article)
    {
        if (!CanIndexArticle(article))
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            // Empty query lets the service compose title + opening content, which embeds closer to the stored chunk than the title alone.
            _smokeResult = await RagSmokeTestAppService.RunAsync(article.ProjectId, article.Id, string.Empty);
        }, $"{LoadingKeys.Smoke}-{article.Id}");
    }

    private string FormatSmokeDiagnostics(KBFeatureReadinessSmokeTestDto result)
    {
        var topScore = result.TopScore.HasValue ? result.TopScore.Value.ToString("0.00") : "-";
        var articleScore = result.ArticleScore.HasValue ? result.ArticleScore.Value.ToString("0.00") : "-";
        return L[
            "KnowledgeBase:RagSmokeDiagnostics",
            result.RetrievableChunkCount,
            result.HitCount,
            topScore,
            articleScore,
            result.MinSimilarityUsed.ToString("0.00")];
    }

    private async Task OnProjectFilterChangedAsync(string? value)
    {
        _projectId = value ?? string.Empty;

        if (!string.IsNullOrWhiteSpace(_languageCode) &&
            !LanguageFilterOptions.Contains(_languageCode, StringComparer.OrdinalIgnoreCase))
        {
            _languageCode = string.Empty;
        }

        await LoadSelectedProjectAsync();
    }

    private async Task LoadSelectedProjectAsync()
    {
        _selectedProject = null;
        if (!Guid.TryParse(_projectId, out var projectGuid))
        {
            return;
        }

        try
        {
            _selectedProject = await ProjectAppService.GetAsync(projectGuid);
        }
        catch
        {
            _selectedProject = null;
        }
    }

    private Task RefreshAsync() => LoadArticlesAsync();

    private Task ApplyFiltersAsync() => LoadArticlesAsync();

    private async Task ClearFiltersAsync()
    {
        _projectId = string.Empty;
        _languageCode = string.Empty;
        _status = ArticleStatus.Published.ToString();
        _selectedProject = null;
        await LoadArticlesAsync();
    }

    private async Task HandleFilterKeyDown(KeyboardEventArgs args)
    {
        if (args.Key == "Enter")
        {
            await ApplyFiltersAsync();
        }
    }

    private bool CanIndexArticle(KBArticleListDto article) =>
        article.Status == ArticleStatus.Published &&
        _isRagAvailable &&
        GetIndexingStatus(article.Id)?.HasRagWorkspace == true;

    private bool CanIndexArticleById(Guid articleId)
    {
        var article = _articles.FirstOrDefault(x => x.Id == articleId);
        return article != null && CanIndexArticle(article);
    }

    private KBArticleIndexingStatusDto? GetIndexingStatus(Guid articleId) =>
        _indexingStatuses.GetValueOrDefault(articleId);

    private IReadOnlyList<string> GetLanguageFilterOptions()
    {
        if (_selectedProject?.Languages is { Count: > 0 } languages)
        {
            return languages
                .Select(x => x.LanguageCode)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        IEnumerable<KBProjectListDto> projects = _projects;
        if (Guid.TryParse(_projectId, out var projectId))
        {
            projects = projects.Where(x => x.Id == projectId);
        }

        return projects
            .SelectMany(project =>
            {
                if (project.Languages.Count > 0)
                {
                    return project.Languages.Select(language => language.LanguageCode);
                }

                return string.IsNullOrWhiteSpace(project.DefaultLanguage)
                    ? Array.Empty<string>()
                    : [project.DefaultLanguage];
            })
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static Guid? TryParseGuid(string? value) => Guid.TryParse(value, out var parsed) ? parsed : null;

    private static TEnum? TryParseEnum<TEnum>(string? value) where TEnum : struct =>
        Enum.TryParse<TEnum>(value, out var parsed) ? parsed : null;
}
