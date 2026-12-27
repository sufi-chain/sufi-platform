using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Files;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.Menus.Menus;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Pages.Imports;

public partial class ImportReview : KnowledgeBaseComponentBase
{
    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    private IKBProjectAppService ProjectAppService => LazyGetRequiredService(ref _projectAppService);
    private IKBProjectAppService? _projectAppService;
    private IKBArticleAppService ArticleAppService => LazyGetRequiredService(ref _articleAppService);
    private IKBArticleAppService? _articleAppService;
    private IMenuItemAppService MenuItemAppService => LazyGetRequiredService(ref _menuItemAppService);
    private IMenuItemAppService? _menuItemAppService;
    private IMenuAppService MenuAppService => LazyGetRequiredService(ref _menuAppService);
    private IMenuAppService? _menuAppService;

    private IReadOnlyList<KBProjectListDto> _projects = Array.Empty<KBProjectListDto>();
    private IReadOnlyList<MenuItemTreeDto> _categories = Array.Empty<MenuItemTreeDto>();
    private List<KBImportedFileDto> _drafts = [];
    private bool _importDialogOpen;
    private bool _defaultsApplied;
    private string? _projectId;
    private string? _categoryId;
    private string _languageCode = "en";

    private IReadOnlyList<HelpDeskProjectLanguageDto> SelectedProjectLanguages
    {
        get
        {
            var project = _projects.FirstOrDefault(item => item.Id.ToString() == _projectId);
            if (project?.Languages is { Count: > 0 } languages)
            {
                return languages;
            }

            return Array.Empty<HelpDeskProjectLanguageDto>();
        }
    }

    private bool SelectedLanguageMissing =>
        !string.IsNullOrWhiteSpace(_languageCode) &&
        !SelectedProjectLanguages.Any(language => language.LanguageCode == _languageCode);

    protected override async Task OnInitializedAsync()
    {
        PageLayout.Title = L["KnowledgeBase:ImportQueueReview"];
        var projects = await ProjectAppService.GetListAsync(new GetKBProjectsInput { MaxResultCount = 100, IsActive = true });
        _projects = projects.Items;
        // Defer default Value assignment until after options render once.
        // Setting Guid values before SbSelectOption registration shows raw Guids in the trigger.
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender || _defaultsApplied || _projects.Count == 0)
        {
            return;
        }

        _defaultsApplied = true;
        _languageCode = _projects[0].DefaultLanguage;

        // 1) Options already rendered with null Value — now set project.
        _projectId = _projects[0].Id.ToString();
        await InvokeAsync(StateHasChanged);

        // 2) Load category options with Value still null, render, then select.
        await LoadCategoryOptionsAsync();
        await InvokeAsync(StateHasChanged);
        _categoryId = _categories.FirstOrDefault()?.Id.ToString();
        await InvokeAsync(StateHasChanged);
    }

    private async Task OpenImportDialogAsync()
    {
        _importDialogOpen = true;
        await InvokeAsync(StateHasChanged);
    }

    private async Task OnImportDialogOpenChangedAsync(bool value)
    {
        _importDialogOpen = value;
        await InvokeAsync(StateHasChanged);
    }

    private async Task OnImportedAsync(KBImportedFileDto importedFile)
    {
        _drafts.Add(importedFile);
        await InvokeAsync(StateHasChanged);
    }

    private async Task CreateArticleFromDraftAsync(KBImportedFileDto draft)
    {
        if (!Guid.TryParse(_projectId, out var projectId) || !Guid.TryParse(_categoryId, out var categoryId))
        {
            await Message.ErrorAsync(L["KnowledgeBase:ProjectAndCategoryRequired"]);
            return;
        }

        var created = await ArticleAppService.CreateAsync(new CreateKBArticleDto
        {
            ProjectId = projectId,
            CategoryId = categoryId,
            Title = Path.GetFileNameWithoutExtension(draft.FileName),
            Slug = Slugify(Path.GetFileNameWithoutExtension(draft.FileName)),
            Content = draft.Markdown,
            LanguageCode = _languageCode,
            Visibility = ArticleVisibility.Public
        });
        _drafts.Remove(draft);
        NavigationManager.NavigateTo($"/panel/works/kb/articles/{created.Id}/edit");
    }

    private Task RemoveDraftAsync(KBImportedFileDto draft)
    {
        _drafts.Remove(draft);
        return Task.CompletedTask;
    }

    private async Task OnProjectChangedAsync(string? value)
    {
        _projectId = value;
        _categoryId = null;
        _categories = Array.Empty<MenuItemTreeDto>();
        var project = _projects.FirstOrDefault(x => x.Id.ToString() == _projectId);
        if (project != null)
        {
            _languageCode = project.DefaultLanguage;
        }

        await InvokeAsync(StateHasChanged);
        await LoadCategoryOptionsAsync();
        await InvokeAsync(StateHasChanged);
        _categoryId = _categories.FirstOrDefault()?.Id.ToString();
        await InvokeAsync(StateHasChanged);
    }

    private async Task LoadCategoryOptionsAsync()
    {
        if (!Guid.TryParse(_projectId, out var projectId))
        {
            _categories = Array.Empty<MenuItemTreeDto>();
            return;
        }

        try
        {
            var menu = await MenuAppService.GetByNameAsync(KnowledgeBaseConsts.CategoryMenuContextType, projectId, KnowledgeBaseConsts.CategoryMenuName);
            _categories = Flatten(await MenuItemAppService.GetTreeAsync(new GetMenuTreeInput { MenuId = menu.Id })).ToList();
        }
        catch
        {
            _categories = Array.Empty<MenuItemTreeDto>();
        }
    }

    private static IEnumerable<MenuItemTreeDto> Flatten(IEnumerable<MenuItemTreeDto> items)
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

    private static string Slugify(string value) => string.Join('-', value.Trim().ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));
}
