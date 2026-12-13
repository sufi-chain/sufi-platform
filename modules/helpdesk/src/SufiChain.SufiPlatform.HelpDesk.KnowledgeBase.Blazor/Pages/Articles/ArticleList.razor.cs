using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Search;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiBlazor.Components;
using SufiChain.SufiBlazor.Components.Data;
using SufiChain.SufiBlazor.Components.Feedback;
using SufiChain.SufiBlazor.Contracts.Data;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Permissions;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Pages.Articles;

public partial class ArticleList : KnowledgeBaseComponentBase
{
    private static class LoadingKeys
    {
        public const string LoadArticles = "load-articles";
        public const string LoadProjects = "load-projects";
        public const string Publish = "publish";
        public const string Unpublish = "unpublish";
        public const string Archive = "archive";
        public const string Delete = "delete";
        public const string Reindex = "reindex";
    }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    // Deep-link support for the host Platform Guide navigation (categories > menus):
    // /panel/helpdesk/kb/articles?projectId=<id>&categoryId=<id> pre-filters the grid.
    [SupplyParameterFromQuery(Name = "projectId")]
    public Guid? QueryProjectId { get; set; }

    [SupplyParameterFromQuery(Name = "categoryId")]
    public Guid? QueryCategoryId { get; set; }

    private IKBArticleAppService ArticleAppService => LazyGetRequiredService(ref _articleAppService);
    private IKBArticleAppService? _articleAppService;

    private IKBProjectAppService ProjectAppService => LazyGetRequiredService(ref _projectAppService);
    private IKBProjectAppService? _projectAppService;

    private IKBSearchAppService SearchAppService => LazyGetRequiredService(ref _searchAppService);
    private IKBSearchAppService? _searchAppService;

    private SbDataGrid<KBArticleListDto>? _gridRef;
    private IReadOnlyList<KBProjectListDto> _projects = Array.Empty<KBProjectListDto>();
    private int _pageIndex;
    private int _pageSize = 20;
    private long _totalCount;
    private string? _keyword;
    private string _languageCode = string.Empty;
    private string _projectId = string.Empty;
    private string _status = string.Empty;
    private string _visibility = string.Empty;
    private Guid? _categoryId;
    private HashSet<Guid> _selectedArticleIds = new();
    private bool _canViewProjects;
    private bool _canPublish;
    private bool _canEdit;
    private bool _canDelete;
    private bool HasSelectedArticles => _selectedArticleIds.Count > 0;

    private bool HasActiveFilters =>
        !string.IsNullOrWhiteSpace(_keyword) ||
        !string.IsNullOrWhiteSpace(_projectId) ||
        _categoryId.HasValue ||
        !string.IsNullOrWhiteSpace(_languageCode) ||
        !string.IsNullOrWhiteSpace(_status) ||
        !string.IsNullOrWhiteSpace(_visibility);

    private IReadOnlyList<LanguageFilterOption> LanguageFilterOptions => GetLanguageFilterOptions();

    private AbpLocalizationOptions LocalizationOptions =>
        LazyGetRequiredService(ref _localizationOptions)!.Value;
    private IOptions<AbpLocalizationOptions>? _localizationOptions;

    protected override async Task OnInitializedAsync()
    {
        PageLayout.Title = L["KBArticles"];
        // Honor deep-link query params from the host Platform Guide navigation.
        if (QueryProjectId.HasValue)
        {
            _projectId = QueryProjectId.Value.ToString();
        }
        _categoryId = QueryCategoryId;

        _canViewProjects = await IsGrantedAsync(KnowledgeBasePermissions.Projects.Default);
        _canPublish = await IsGrantedAsync(KnowledgeBasePermissions.Articles.Publish);
        _canEdit = await IsGrantedAsync(KnowledgeBasePermissions.Articles.Edit);
        _canDelete = await IsGrantedAsync(KnowledgeBasePermissions.Articles.Delete);
        if (_canViewProjects)
        {
            await LoadProjectsAsync();
            ApplyDefaultLanguageFilter();
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (firstRender)
        {
            await ExecuteWithLoadingAsync(
                () => _gridRef?.RefreshDataAsync() ?? Task.CompletedTask,
                LoadingKeys.LoadArticles);
        }
    }

    private async Task LoadProjectsAsync()
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            var result = await ProjectAppService.GetListAsync(new GetKBProjectsInput
            {
                MaxResultCount = 100,
                IsActive = true
            });
            _projects = result.Items;
        }, LoadingKeys.LoadProjects);
    }

    private async Task<SbDataResponse<KBArticleListDto>> LoadArticlesDataAsync(SbDataRequest request)
    {
        var columnKeyword = request.GetFilterValue("Title", "Slug");
        var keyword = ArticleListSearchGate.Keyword(columnKeyword, _keyword);
        var result = await ArticleAppService.GetListAsync(new GetKBArticlesInput
        {
            Sorting = request.Sorts.Count > 0
                ? string.Join(", ", request.Sorts.Select(s => s.Direction == SbSortDirection.Descending ? $"{s.Field} DESC" : s.Field))
                : "Title",
            SkipCount = Math.Max(0, request.PageIndex * request.PageSize),
            MaxResultCount = request.PageSize,
            ProjectId = TryParseGuid(_projectId),
            CategoryId = _categoryId,
            Keyword = keyword,
            LanguageCode = request.GetFilterValue("LanguageCode") ?? (string.IsNullOrWhiteSpace(_languageCode) ? null : _languageCode),
            Status = TryParseEnum<ArticleStatus>(request.GetFilterValue("Status") ?? _status),
            Visibility = TryParseEnum<ArticleVisibility>(request.GetFilterValue("Visibility") ?? _visibility)
        });

        _totalCount = result.TotalCount;
        if (ArticleListSearchGate.Stale(keyword, columnKeyword, _keyword))
        {
            _ = InvokeAsync(RefreshArticlesGridAsync);
        }

        return new SbDataResponse<KBArticleListDto>(result.Items, result.TotalCount);
    }

    private Task RefreshArticlesGridAsync()
    {
        return ExecuteWithLoadingAsync(
            () => _gridRef?.RefreshDataAsync() ?? Task.CompletedTask,
            LoadingKeys.LoadArticles);
    }

    private Task CreateArticleAsync()
    {
        NavigationManager.NavigateTo(Guid.TryParse(_projectId, out var projectId)
            ? KnowledgeBasePublicRoutes.CreateArticle(projectId)
            : KnowledgeBasePublicRoutes.CreateArticle());
        return Task.CompletedTask;
    }

    private Task EditArticleAsync(Guid id)
    {
        NavigationManager.NavigateTo($"/panel/helpdesk/kb/articles/{id}/edit");
        return Task.CompletedTask;
    }

    private async Task PublishArticleAsync(Guid id)
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            await ArticleAppService.PublishAsync(id, new PublishKBArticleDto
            {
                CommitMessage = L["KnowledgeBase:PublishedFromAdminEditor"]
            });
            await Message.SuccessAsync(L["KnowledgeBase:ArticlePublished"]);
            await RefreshArticlesGridAsync();
        }, $"{LoadingKeys.Publish}-{id}");
    }

    private async Task UnpublishArticleAsync(Guid id)
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            await ArticleAppService.UnpublishAsync(id);
            await Message.SuccessAsync(L["KnowledgeBase:ArticleUnpublished"]);
            await RefreshArticlesGridAsync();
        }, $"{LoadingKeys.Unpublish}-{id}");
    }

    private async Task ArchiveArticleAsync(Guid id)
    {
        if (!await Message.ConfirmAsync(L["KnowledgeBase:ConfirmArchiveArticle"]))
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await ArticleAppService.ArchiveAsync(id);
            await Message.SuccessAsync(L["KnowledgeBase:ArticleArchived"]);
            await RefreshArticlesGridAsync();
        }, $"{LoadingKeys.Archive}-{id}");
    }

    private async Task DeleteArticleAsync(Guid id)
    {
        if (!await Message.ConfirmAsync(L["KnowledgeBase:ConfirmDeleteArticle"]))
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await ArticleAppService.DeleteAsync(id);
            await Message.SuccessAsync(L["KnowledgeBase:ArticleDeleted"]);
            await RefreshArticlesGridAsync();
        }, $"{LoadingKeys.Delete}-{id}");
    }

    private bool IsSelected(Guid id) => _selectedArticleIds.Contains(id);

    private void SetSelected(Guid id, bool selected)
    {
        if (selected)
        {
            _selectedArticleIds.Add(id);
        }
        else
        {
            _selectedArticleIds.Remove(id);
        }
    }

    private async Task BulkPublishAsync()
    {
        foreach (var id in _selectedArticleIds.ToList())
        {
            await ArticleAppService.PublishAsync(id, new PublishKBArticleDto { CommitMessage = L["KnowledgeBase:PublishedFromAdminEditor"] });
        }
        _selectedArticleIds.Clear();
        await Message.SuccessAsync(L["KnowledgeBase:BulkActionCompleted"]);
        await RefreshArticlesGridAsync();
    }

    private async Task BulkArchiveAsync()
    {
        var count = _selectedArticleIds.Count;
        if (count == 0 || !await Message.ConfirmAsync(L["KnowledgeBase:ConfirmBulkArchive", count]))
        {
            return;
        }

        foreach (var id in _selectedArticleIds.ToList())
        {
            await ArticleAppService.ArchiveAsync(id);
        }
        _selectedArticleIds.Clear();
        await Message.SuccessAsync(L["KnowledgeBase:BulkActionCompleted"]);
        await RefreshArticlesGridAsync();
    }

    private async Task RefreshSearchIndexAsync()
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            await SearchAppService.ReindexAsync(new KBSearchInput
            {
                ProjectId = TryParseGuid(_projectId),
                LanguageCode = string.IsNullOrWhiteSpace(_languageCode) ? null : _languageCode,
                Status = TryParseEnum<ArticleStatus>(_status),
                Visibility = TryParseEnum<ArticleVisibility>(_visibility),
                PublicOnly = false
            });
            await Message.SuccessAsync(L["KnowledgeBase:SearchIndexRefreshRequested"]);
        }, LoadingKeys.Reindex);
    }

    private async Task RefreshAsync()
    {
        if (_canViewProjects)
        {
            await LoadProjectsAsync();
        }

        await RefreshArticlesGridAsync();
    }

    private async Task ApplyFiltersAsync()
    {
        _pageIndex = 0;
        await RefreshArticlesGridAsync();
    }

    private async Task ClearFiltersAsync()
    {
        _keyword = null;
        _projectId = string.Empty;
        _languageCode = string.Empty;
        _status = string.Empty;
        _visibility = string.Empty;
        _categoryId = null;
        _pageIndex = 0;
        await RefreshArticlesGridAsync();
    }

    private async Task OnProjectFilterChangedAsync(string? value)
    {
        _projectId = value ?? string.Empty;
        // A category belongs to a single project; resetting the project clears the category filter.
        _categoryId = null;
        ApplyDefaultLanguageFilter(force: true);

        await InvokeAsync(StateHasChanged);
    }

    private async Task HandleFilterKeyDown(KeyboardEventArgs args)
    {
        if (args.Key == "Enter")
        {
            await ApplyFiltersAsync();
        }
    }

    private IReadOnlyList<LanguageFilterOption> GetLanguageFilterOptions()
    {
        var byCode = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var project in GetScopedProjects())
        {
            if (project.Languages.Count > 0)
            {
                foreach (var language in project.Languages)
                {
                    AddLanguageOption(byCode, language.LanguageCode, language.DisplayName);
                }
            }
            else if (!string.IsNullOrWhiteSpace(project.DefaultLanguage))
            {
                AddLanguageOption(byCode, project.DefaultLanguage, null);
            }
        }

        return byCode
            .Select(pair => new LanguageFilterOption(pair.Key, pair.Value))
            .OrderBy(option => option.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private void AddLanguageOption(IDictionary<string, string> byCode, string? code, string? displayName)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return;
        }

        var trimmed = code.Trim();
        if (byCode.ContainsKey(trimmed))
        {
            return;
        }

        byCode[trimmed] = ArticleListLanguageLabels.Resolve(trimmed, displayName, LocalizationOptions.Languages);
    }

    internal readonly record struct LanguageFilterOption(string Code, string DisplayName);

    private void ApplyDefaultLanguageFilter(bool force = false)
    {
        if (!force && !string.IsNullOrWhiteSpace(_languageCode))
        {
            return;
        }

        var projects = GetScopedProjects().ToList();
        if (projects.Count == 0)
        {
            _languageCode = string.Empty;
            return;
        }

        var defaultLanguages = projects
            .Select(x => x.DefaultLanguage)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        // Only auto-select when the current project scope has one clear primary language.
        // Across mixed projects, keep "All Languages" and let list mapping prefer each
        // project's configured default translation.
        if (defaultLanguages.Count == 1)
        {
            _languageCode = defaultLanguages[0];
            return;
        }

        _languageCode = string.Empty;
    }

    private IEnumerable<KBProjectListDto> GetScopedProjects()
    {
        IEnumerable<KBProjectListDto> projects = _projects;

        if (Guid.TryParse(_projectId, out var projectId))
        {
            projects = projects.Where(x => x.Id == projectId);
        }

        return projects;
    }

    private async Task OnPageIndexChangedAsync(int pageIndex)
    {
        _pageIndex = pageIndex;
        await RefreshArticlesGridAsync();
    }

    private async Task OnPageSizeChangedAsync(int pageSize)
    {
        _pageSize = pageSize;
        _pageIndex = 0;
        await RefreshArticlesGridAsync();
    }

    private static Guid? TryParseGuid(string? value)
    {
        return Guid.TryParse(value, out var parsed) ? parsed : null;
    }

    private static TEnum? TryParseEnum<TEnum>(string? value) where TEnum : struct
    {
        return Enum.TryParse<TEnum>(value, out var parsed) ? parsed : null;
    }

    private SbColor GetStatusColor(ArticleStatus status)
    {
        return status switch
        {
            ArticleStatus.Draft => SbColor.Warning,
            ArticleStatus.Published => SbColor.Success,
            ArticleStatus.Archived => SbColor.Muted,
            _ => SbColor.Default
        };
    }

    private IReadOnlyList<SbFilterOption> StatusFilterItems =>
        Enum.GetValues<ArticleStatus>()
            .Select(status => new SbFilterOption(status.ToString(), GetStatusText(status)))
            .ToList();

    private IReadOnlyList<SbFilterOption> VisibilityFilterItems =>
        Enum.GetValues<ArticleVisibility>()
            .Select(visibility => new SbFilterOption(visibility.ToString(), GetVisibilityText(visibility)))
            .ToList();

    private string GetStatusText(ArticleStatus status)
    {
        return status switch
        {
            ArticleStatus.Draft => L["ArticleStatus:Draft"],
            ArticleStatus.Published => L["ArticleStatus:Published"],
            ArticleStatus.Archived => L["ArticleStatus:Archived"],
            _ => status.ToString()
        };
    }

    private string GetVisibilityText(ArticleVisibility visibility)
    {
        return visibility switch
        {
            ArticleVisibility.Public => L["ArticleVisibility:Public"],
            ArticleVisibility.Internal => L["ArticleVisibility:Internal"],
            ArticleVisibility.Private => L["ArticleVisibility:Private"],
            _ => visibility.ToString()
        };
    }
}
