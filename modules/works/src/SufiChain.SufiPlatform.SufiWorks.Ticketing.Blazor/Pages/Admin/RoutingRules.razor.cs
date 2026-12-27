using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Intake;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Routing;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Pages.Admin;

public partial class RoutingRules : TicketingComponentBase
{
    private static class LoadingKeys
    {
        public const string Load = "load";
        public const string Save = "save";
    }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;

    private IRoutingRuleAppService RoutingRuleAppService => LazyGetRequiredService(ref _routingRuleAppService);
    private IRoutingRuleAppService? _routingRuleAppService;

    private IReadOnlyList<RoutingRuleDto> _items = Array.Empty<RoutingRuleDto>();
    private bool _dialogOpen;
    private int _dialogGeneration;
    private int? _pendingCloseGeneration;
    private readonly SettingsDialogClose _close = new();
    private bool _isCreate;
    private Guid _editId;
    private UpdateRoutingRuleDto _edit = new();
    private Guid? _categoryId;
    private List<TicketIntakeCategoryInput> _categories = [];
    private ITicketIntakeAppService Intake => LazyGetRequiredService(ref _intake);
    private ITicketIntakeAppService? _intake;
    private string CategoryKey => _categoryId?.ToString("D") ?? string.Empty;

    private Task OnCategoryChanged(string? value)
    {
        _categoryId = Guid.TryParse(value, out var id) ? id : null;
        return Task.CompletedTask;
    }

    protected override async Task OnInitializedAsync()
    {
        if (!HelpDeskEmbedded)
        {
            PageLayout.Title = L["Menu:TicketingRoutingRules"];
        }
        if (HelpDeskProjectId is Guid projectId)
        {
            var settings = await Intake.GetSettingsAsync(projectId);
            _categories = settings.Categories;
        }

        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            var result = await RoutingRuleAppService.GetListAsync(new GetRoutingRulesInput
            {
                TenantGlobalOnly = true,
                MaxResultCount = 1000,
                SkipCount = 0,
                Sorting = "Order"
            });
            _items = result.Items;
        }, LoadingKeys.Load);
    }

    private Task OpenCreateAsync()
    {
        _isCreate = true;
        _editId = Guid.Empty;
        _edit = new UpdateRoutingRuleDto
        {
            ProjectId = null,
            IsActive = true
        };
        _categoryId = null;
        _close.Capture(EditSnapshot());
        return OpenDialogAsync();
    }

    private Task OpenEditAsync(RoutingRuleDto item)
    {
        _isCreate = false;
        _editId = item.Id;
        _edit = new UpdateRoutingRuleDto
        {
            Name = item.Name,
            OrganizationUnitId = item.OrganizationUnitId,
            ProjectId = null,
            CategoryId = item.CategoryId,
            RequiredRoleId = item.RequiredRoleId,
            Order = item.Order,
            IsActive = item.IsActive
        };
        _categoryId = item.CategoryId;
        _close.Capture(EditSnapshot());
        return OpenDialogAsync();
    }

    private Task OpenDialogAsync()
    {
        // One dialog stays mounted. A close that already started captured the previous
        // generation and cannot clear this open.
        _dialogGeneration++;
        _dialogOpen = true;
        StateHasChanged();
        return Task.CompletedTask;
    }

    private Guid? GetSelectedOrganizationUnitId()
        => _edit.OrganizationUnitId == Guid.Empty ? null : _edit.OrganizationUnitId;

    private Task OnOrganizationUnitIdChangedAsync(Guid? organizationUnitId)
    {
        _edit.OrganizationUnitId = organizationUnitId ?? Guid.Empty;
        return Task.CompletedTask;
    }

    private async Task SaveAsync()
    {
        if (_edit.OrganizationUnitId == Guid.Empty)
        {
            await Message.ErrorAsync(L["Ticketing:Team"]);
            return;
        }

        _edit.ProjectId = null;
        _edit.CategoryId = _categoryId;

        await ExecuteWithLoadingAsync(async () =>
        {
            if (_isCreate)
            {
                await RoutingRuleAppService.CreateAsync(new CreateRoutingRuleDto
                {
                    Name = _edit.Name,
                    OrganizationUnitId = _edit.OrganizationUnitId,
                    ProjectId = null,
                    CategoryId = _edit.CategoryId,
                    RequiredRoleId = _edit.RequiredRoleId,
                    Order = _edit.Order
                });
            }
            else
            {
                await RoutingRuleAppService.UpdateAsync(_editId, _edit);
            }

            _dialogOpen = false;
            await Message.SuccessAsync(L["SavedSuccessfully"]);
            await LoadAsync();
        }, LoadingKeys.Save);
    }

    private async Task DeleteAsync(Guid id)
    {
        if (!await Message.ConfirmAsync(L["AreYouSure"]))
        {
            return;
        }

        await RoutingRuleAppService.DeleteAsync(id);
        await Message.SuccessAsync(L["DeletedSuccessfully"]);
        await LoadAsync();
    }

    private async Task RefreshAsync()
    {
        await LoadAsync();
    }

    private bool IsDirty => _close.IsDirty(EditSnapshot());

    private string EditSnapshot() =>
        string.Join('|', _edit.Name, _edit.OrganizationUnitId, _categoryId, _edit.Order, _edit.IsActive, _edit.RequiredRoleId);

    private Task<bool> ConfirmDiscardAsync() =>
        Message.ConfirmAsync(L["Ticketing:DiscardUnsavedChanges"]);

    // Header close runs before SbDialog awaits dialog.close(). Keep that generation
    // so the later OpenChanged(false) cannot clear an open that started after it.
    private void ArmDialogClose()
    {
        _pendingCloseGeneration ??= _dialogGeneration;
    }

    private int TakeCloseGeneration()
    {
        var generation = _pendingCloseGeneration ?? _dialogGeneration;
        _pendingCloseGeneration = null;
        return generation;
    }

    private void SetDialogOpen(int generation, bool open)
    {
        if (!open && generation != _dialogGeneration)
        {
            return;
        }

        _dialogOpen = open;
    }

    private Task OnDialogOpenChangedAsync(bool open)
    {
        var generation = open ? _dialogGeneration : TakeCloseGeneration();
        return _close.HandleOpenChangedAsync(
            open,
            IsDirty,
            ConfirmDiscardAsync,
            value => SetDialogOpen(generation, value),
            () => InvokeAsync(StateHasChanged));
    }

    private Task RequestCloseAsync()
    {
        var generation = _dialogGeneration;
        return _close.RequestCloseAsync(IsDirty, ConfirmDiscardAsync, () => SetDialogOpen(generation, false));
    }
}
