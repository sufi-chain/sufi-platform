using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Search;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Pages;

public partial class KnowledgeBaseSearch : KnowledgeBasePublicComponentBase
{
    [Parameter] public string ProjectKey { get; set; } = string.Empty;
    [Parameter] public string LanguageCode { get; set; } = string.Empty;

    private IKBSearchAppService SearchAppService => LazyGetRequiredService(ref _searchAppService);
    private IKBSearchAppService? _searchAppService;
    private IKBProjectAppService ProjectAppService => LazyGetRequiredService(ref _projectAppService);
    private IKBProjectAppService? _projectAppService;

    private KBPublicProjectDto? _project;
    private Guid ProjectId { get; set; }
    private string _query = string.Empty;
    private IReadOnlyList<KBSearchResultDto> _results = Array.Empty<KBSearchResultDto>();
    private IReadOnlyList<KBSearchFacetDto> _facets = Array.Empty<KBSearchFacetDto>();
    private IReadOnlyList<string> _suggestions = Array.Empty<string>();
    private string _categoryId = string.Empty;
    private long _totalCount;
    private bool _servedFromCache;
    private bool _searched;
    private bool _canonicalRedirect;
    private string TextDirection => _project?.Languages.FirstOrDefault(x => x.LanguageCode == LanguageCode)?.Direction == LanguageDirection.RTL ? "rtl" : "ltr";
    private string SearchTitle => _project == null ? L["KnowledgeBase:SearchArticles"] : $"{L["KnowledgeBase:SearchArticles"]} - {_project.Name}";

    private string CategoryFacetLabel(KBSearchFacetValueDto value)
    {
        if (!string.IsNullOrWhiteSpace(value.DisplayName) && !Guid.TryParse(value.DisplayName, out _))
        {
            return value.DisplayName;
        }

        return L["Category"];
    }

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
            _results = Array.Empty<KBSearchResultDto>();
        }

        if (!_canonicalRedirect && _project == null)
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
            return;
        }

        ProjectId = _project!.Id;

        // Canonicalize Guid-keyed URLs to slug-keyed URLs.
        if (Guid.TryParse(ProjectKey, out _) && !string.IsNullOrWhiteSpace(_project.Slug))
        {
            _canonicalRedirect = true;
            NavigationManager.NavigateTo($"/kb/{_project.Slug}/{LanguageCode}/search{NavigationManager.ToAbsoluteUri(NavigationManager.Uri).Query}");
            return;
        }

        var uri = NavigationManager.ToAbsoluteUri(NavigationManager.Uri);
        var q = GetQueryValue(uri.Query, "q");
        if (!string.IsNullOrWhiteSpace(q))
        {
            _query = q;
            await SearchAsync(false);
        }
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

    private Task SearchAsync() => SearchAsync(true);

    private static string? GetQueryValue(string query, string name)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return null;
        }

        foreach (var pair in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            if (string.Equals(Uri.UnescapeDataString(parts[0]), name, StringComparison.OrdinalIgnoreCase))
            {
                return parts.Length > 1 ? Uri.UnescapeDataString(parts[1].Replace("+", " ")) : string.Empty;
            }
        }

        return null;
    }

    private static Guid? TryParseGuid(string? value)
    {
        return Guid.TryParse(value, out var parsed) ? parsed : null;
    }

    private async Task SearchAsync(bool navigate)
    {
        _searched = true;
        if (string.IsNullOrWhiteSpace(_query))
        {
            _results = Array.Empty<KBSearchResultDto>();
            _facets = Array.Empty<KBSearchFacetDto>();
            _suggestions = Array.Empty<string>();
            _totalCount = 0;
            return;
        }

        if (navigate)
        {
            NavigationManager.NavigateTo($"/kb/{_project!.Slug}/{LanguageCode}/search?q={Uri.EscapeDataString(_query)}", replace: true);
        }

        var result = await SearchAppService.SearchWithFacetsAsync(new KBSearchInput
        {
            ProjectId = ProjectId,
            LanguageCode = LanguageCode,
            CategoryId = TryParseGuid(_categoryId),
            Query = _query,
            PublicOnly = true,
            IncludeFacets = true,
            MaxResultCount = 20
        });
        _results = result.Items;
        _facets = result.Facets;
        _suggestions = result.Suggestions;
        _totalCount = result.TotalCount;
        _servedFromCache = result.ServedFromCache;
    }
}
