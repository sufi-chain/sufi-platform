using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiWorks.Blazor;
using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.SufiWorks.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Budgets;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Localization;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiBlazor.Components;
using SufiChain.SufiBlazor.Components.Forms;
using Volo.Abp.Authorization;

namespace SufiChain.SufiPlatform.SufiWorks.Pages.Projects;

public partial class ProjectList : HelpDeskComponentBase
{
    protected static class LoadingKeys
    {
        public const string Load = "load";
        public const string Save = "save";
        public const string Toggle = "toggle";
    }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;
    [Inject] protected IFeatureChecker FeatureChecker { get; set; } = default!;
    [Inject] protected IStringLocalizer<TicketingResource> TicketingLocalizer { get; set; } = default!;

    [SupplyParameterFromQuery(Name = LegacyLiveChatInboxesRoute.NoticeQueryParameter)]
    public string? InboxesMovedNotice { get; set; }

    protected string WorkLabel => TicketingLocalizer["Ticketing:Work"];

    protected string PlanLabel => TicketingLocalizer["Ticketing:Plan"];

    protected bool ShowInboxesMovedNotice =>
        string.Equals(InboxesMovedNotice, LegacyLiveChatInboxesRoute.NoticeQueryValue, StringComparison.Ordinal);

    private IHelpDeskProjectAppService ProjectAppService => LazyGetRequiredService(ref _projectAppService);
    private IHelpDeskProjectAppService? _projectAppService;
    private IHelpDeskBudgetAppService? _budgetAppService;

    private SbTextArea? _descriptionField;
    private List<HelpDeskProjectListDto> _projects = [];
    private HashSet<Guid> _budgetProjectIds = [];
    private bool _canBudgets;
    private long _totalCount;
    private int _pageIndex;
    private int _pageSize = 20;
    private string? _keyword;
    private string _activeFilter = string.Empty;
    private string _publicFilter = string.Empty;
    private bool _dialogOpen;
    private readonly SettingsDialogClose _close = new();
    private UpdateHelpDeskProjectDto _model = new();
    private bool _saving;
    private string _storageType = StorageType.None.ToString();
    private IReadOnlyList<StorageType> _allowedStorageTypes = [StorageType.None];
    private bool _knowledgeBaseEnabled;

    protected override async Task OnInitializedAsync()
    {
        PageLayout.Title = L["HelpDeskProjects"];
        if (!RendererInfo.IsInteractive)
        {
            return;
        }

        _allowedStorageTypes = await HelpDeskStorageTypeUiHelper.GetAllowedStorageTypesAsync(FeatureChecker);
        _knowledgeBaseEnabled = await FeatureChecker.IsEnabledAsync(HelpDeskFeatures.Names.KnowledgeBase);
        if (AuthorizationService is IAbpAuthorizationService)
        {
            _canBudgets = await AuthorizationService.IsGrantedAsync(HelpDeskPermissions.Budgets.Default);
        }
        if (_canBudgets)
        {
            try
            {
                var budgets = LazyGetRequiredService(ref _budgetAppService);
                _budgetProjectIds = (await budgets.GetProjectsAsync()).Select(project => project.Id).ToHashSet();
            }
            catch (Exception exception)
            {
                Logger.LogWarning(exception, "Budgeted projects could not be loaded for the project cards.");
                _budgetProjectIds = [];
            }
        }

        await LoadAsync();
    }

    protected virtual Task LoadAsync()
    {
        return ExecuteWithLoadingAsync(async () =>
        {
            var result = await ProjectAppService.GetListAsync(new GetHelpDeskProjectsInput
            {
                Sorting = "Name",
                SkipCount = Math.Max(0, _pageIndex * _pageSize),
                MaxResultCount = _pageSize,
                Keyword = _keyword,
                IsActive = bool.TryParse(_activeFilter, out var isActive) ? isActive : null,
                IsKnowledgeBasePublic = bool.TryParse(_publicFilter, out var isPublic) ? isPublic : null
            });
            _projects = result.Items.ToList();
            _totalCount = result.TotalCount;
        }, LoadingKeys.Load);
    }

    protected virtual Task OpenCreateAsync()
    {
        _model = new UpdateHelpDeskProjectDto { IsActive = true };
        _storageType = StorageType.None.ToString();
        _close.Capture(EditSnapshot());
        _dialogOpen = true;
        return Task.CompletedTask;
    }

    protected virtual void OpenSettingsAsync(Guid id)
    {
        NavigationManager.NavigateTo($"/panel/admin/works/projects/{id}/settings");
    }

    protected virtual void OpenHome(Guid id)
    {
        NavigationManager.NavigateTo($"/panel/admin/works/projects/{id}");
    }

    protected virtual async Task ToggleActiveAsync(HelpDeskProjectListDto item)
    {
        var prompt = item.IsActive ? "HelpDesk:DeactivateConfirm" : "HelpDesk:ActivateConfirm";
        if (!await Message.ConfirmAsync(string.Format(L[prompt], item.Name)))
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            var project = await ProjectAppService.GetAsync(item.Id);
            await ProjectAppService.SetActiveAsync(item.Id, !project.IsActive);
            await LoadAsync();
        }, $"{LoadingKeys.Toggle}-{item.Id}");
    }

    protected virtual async Task SaveProjectAsync()
    {
        if (_saving)
        {
            return;
        }

        _saving = true;
        try
        {
            await SaveProjectCoreAsync();
        }
        finally
        {
            _saving = false;
        }
    }

    private async Task SaveProjectCoreAsync()
    {
        if (_descriptionField != null)
        {
            _model.Description = await _descriptionField.GetCommittedValueAsync();
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            var storageType = Enum.TryParse<StorageType>(_storageType, out var parsedStorage) ? parsedStorage : StorageType.None;
            if (!_allowedStorageTypes.Contains(storageType))
            {
                await Message.ErrorAsync(L["HelpDesk:StorageTypeNotAllowed"]);
                return;
            }
            var input = new CreateHelpDeskProjectDto
            {
                Name = _model.Name,
                Key = _model.Key ?? string.Empty,
                Slug = _model.Slug,
                Description = _model.Description,
                StorageType = storageType
            };
            await ProjectAppService.CreateAsync(input);

            _dialogOpen = false;
            await Message.SuccessAsync(L["SavedSuccessfully"]);
            await LoadAsync();
        }, LoadingKeys.Save);
    }

    protected virtual Task CloseDialogAsync() =>
        _close.RequestCloseAsync(IsDirty, ConfirmDiscardAsync, () => _dialogOpen = false);

    protected virtual Task OnDialogOpenChangedAsync(bool open) =>
        _close.HandleOpenChangedAsync(
            open,
            IsDirty,
            ConfirmDiscardAsync,
            value => _dialogOpen = value,
            () => InvokeAsync(StateHasChanged));

    private bool IsDirty => _close.IsDirty(EditSnapshot());

    private string EditSnapshot() =>
        string.Join('|', _model.Name, _model.Key, _model.Slug, _model.Description, _storageType);

    private Task<bool> ConfirmDiscardAsync() =>
        Message.ConfirmAsync(L["HelpDesk:DiscardUnsavedChanges"]);

    protected virtual Task RefreshAsync() => LoadAsync();

    protected virtual async Task ApplyFiltersAsync()
    {
        _pageIndex = 0;
        await LoadAsync();
    }

    protected virtual async Task OnPageIndexChangedAsync(int pageIndex)
    {
        _pageIndex = pageIndex;
        await LoadAsync();
    }

    protected bool IsKnowledgeBaseLive(HelpDeskProjectListDto project) =>
        project.IsActive && project.IsKnowledgeBasePublic && !string.IsNullOrWhiteSpace(project.Slug);

    protected string PublicKnowledgeBaseUrl(HelpDeskProjectListDto project) =>
        NavigationManager.ToAbsoluteUri($"/kb/{project.Slug}/{project.DefaultLanguage}").ToString();

    protected string PublicStateIcon(HelpDeskProjectListDto project) =>
        project.IsKnowledgeBasePublic ? "globe" : "lock";

    protected SbColor PublicStateColor(HelpDeskProjectListDto project) =>
        !project.IsKnowledgeBasePublic ? SbColor.Muted : project.IsActive ? SbColor.Success : SbColor.Warning;

    protected string PublicStateText(HelpDeskProjectListDto project) =>
        !project.IsKnowledgeBasePublic
            ? L["HelpDesk:KnowledgeBaseNotPublic"]
            : project.IsActive
                ? L["HelpDesk:KnowledgeBasePublicBadge"]
                : L["HelpDesk:KnowledgeBasePublicInactive"];

    protected string PublicStateTooltip(HelpDeskProjectListDto project) =>
        !project.IsKnowledgeBasePublic
            ? L["HelpDesk:KnowledgeBaseNotPublicTooltip"]
            : project.IsActive
                ? L["HelpDesk:KnowledgeBasePublicLiveTooltip"]
                : L["HelpDesk:KnowledgeBasePublicInactiveTooltip"];

    protected virtual async Task OnPageSizeChangedAsync(int pageSize)
    {
        _pageSize = pageSize;
        _pageIndex = 0;
        await LoadAsync();
    }
}
