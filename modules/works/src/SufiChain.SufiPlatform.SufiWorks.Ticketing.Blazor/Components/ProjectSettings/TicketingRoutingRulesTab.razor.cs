using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Intake;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Routing;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Components.ProjectSettings;

public partial class TicketingRoutingRulesTab
{
    private static class LoadingKeys
    {
        public const string Load = "load-routing";
        public const string Save = "save-routing";
    }

    [Parameter] public Guid ProjectId { get; set; }

    private IRoutingRuleAppService RoutingRuleAppService => LazyGetRequiredService(ref _routingRuleAppService);
    private IRoutingRuleAppService? _routingRuleAppService;
    private ITicketIntakeAppService IntakeAppService => LazyGetRequiredService(ref _intakeAppService);
    private ITicketIntakeAppService? _intakeAppService;

    private IReadOnlyList<RoutingRuleDto> _items = Array.Empty<RoutingRuleDto>();
    private IReadOnlyList<TicketIntakeCategoryInput> _categories = [];
    private bool _loaded;
    private bool _loadFailed;
    private bool _dialogOpen;
    private readonly SettingsDialogClose _close = new();
    private bool _isCreate;
    private Guid _editId;
    private UpdateRoutingRuleDto _edit = new();

    protected override async Task OnParametersSetAsync()
    {
        if (ProjectId != Guid.Empty)
        {
            await LoadAsync();
        }
    }

    private async Task LoadAsync()
    {
        var failed = false;
        try
        {
            var result = await RoutingRuleAppService.GetListAsync(new GetRoutingRulesInput
            {
                ProjectId = ProjectId,
                MaxResultCount = 1000,
                SkipCount = 0,
                Sorting = "Order"
            });
            _items = result.Items;
            await LoadCategoriesAsync();
        }
        catch (Exception exception)
        {
            failed = true;
            Logger.LogWarning(exception, "Routing rules could not be loaded for {ProjectId}.", ProjectId);
        }
        finally
        {
            _loaded = true;
            _loadFailed = failed;
        }
    }

    private Task OpenCreateAsync()
    {
        _isCreate = true;
        _editId = Guid.Empty;
        _edit = new UpdateRoutingRuleDto { ProjectId = ProjectId, IsActive = true };
        _close.Capture(EditSnapshot());
        _dialogOpen = true;
        return Task.CompletedTask;
    }

    private Task OpenEditAsync(RoutingRuleDto item)
    {
        _isCreate = false;
        _editId = item.Id;
        _edit = new UpdateRoutingRuleDto
        {
            Name = item.Name,
            OrganizationUnitId = item.OrganizationUnitId,
            ProjectId = ProjectId,
            CategoryId = item.CategoryId,
            RequiredRoleId = item.RequiredRoleId,
            Order = item.Order,
            IsActive = item.IsActive
        };
        _close.Capture(EditSnapshot());
        _dialogOpen = true;
        return Task.CompletedTask;
    }

    private async Task LoadCategoriesAsync()
    {
        try
        {
            var settings = await IntakeAppService.GetSettingsAsync(ProjectId);
            _categories = settings.Categories.Where(category => category.IsActive).ToList();
        }
        catch (Exception)
        {
            _categories = [];
        }
    }

    private string CategoryKey => _edit.CategoryId?.ToString("D") ?? string.Empty;

    private Task OnCategoryChanged(string? value)
    {
        _edit.CategoryId = Guid.TryParse(value, out var categoryId) ? categoryId : null;
        return Task.CompletedTask;
    }

    private Task OnRequiredRoleChanged(Guid? roleId)
    {
        _edit.RequiredRoleId = roleId;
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

        _edit.ProjectId = ProjectId;

        await ExecuteWithLoadingAsync(async () =>
        {
            if (_isCreate)
            {
                await RoutingRuleAppService.CreateAsync(new CreateRoutingRuleDto
                {
                    Name = _edit.Name,
                    OrganizationUnitId = _edit.OrganizationUnitId,
                    ProjectId = ProjectId,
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

    private bool IsDirty => _close.IsDirty(EditSnapshot());

    private string EditSnapshot() =>
        string.Join('|', _edit.Name, _edit.OrganizationUnitId, _edit.Order, _edit.IsActive, _edit.RequiredRoleId, _edit.CategoryId);

    private Task<bool> ConfirmDiscardAsync() =>
        Message.ConfirmAsync(L["Ticketing:DiscardUnsavedChanges"]);

    private Task OnDialogOpenChangedAsync(bool open) =>
        _close.HandleOpenChangedAsync(
            open,
            IsDirty,
            ConfirmDiscardAsync,
            value => _dialogOpen = value,
            () => InvokeAsync(StateHasChanged));

    private Task RequestCloseAsync() =>
        _close.RequestCloseAsync(IsDirty, ConfirmDiscardAsync, () => _dialogOpen = false);
}
