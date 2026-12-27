using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Routing;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Components.ProjectSettings;

public partial class TicketingWorkQueuesTab
{
    private static class LoadingKeys
    {
        public const string Load = "load-queues";
        public const string Save = "save-queues";
    }

    [Parameter] public Guid ProjectId { get; set; }

    private IWorkQueueAppService WorkQueueAppService => LazyGetRequiredService(ref _workQueueAppService);
    private IWorkQueueAppService? _workQueueAppService;

    private IReadOnlyList<WorkQueueDto> _items = Array.Empty<WorkQueueDto>();
    private bool _loaded;
    private bool _loadFailed;
    private bool _dialogOpen;
    private readonly SettingsDialogClose _close = new();
    private bool _isCreate;
    private Guid _editId;
    private UpdateWorkQueueDto _edit = new();
    private string _priorityFilterValue = string.Empty;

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
            var result = await WorkQueueAppService.GetListAsync(new GetWorkQueuesInput
            {
                ProjectId = ProjectId,
                MaxResultCount = 1000,
                SkipCount = 0,
                Sorting = "Name"
            });
            _items = result.Items;
        }
        catch (Exception exception)
        {
            failed = true;
            Logger.LogWarning(exception, "Work queues could not be loaded for {ProjectId}.", ProjectId);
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
        _edit = new UpdateWorkQueueDto { ProjectId = ProjectId, IsActive = true };
        _priorityFilterValue = string.Empty;
        _close.Capture(EditSnapshot());
        _dialogOpen = true;
        return Task.CompletedTask;
    }

    private Task OpenEditAsync(WorkQueueDto item)
    {
        _isCreate = false;
        _editId = item.Id;
        _edit = new UpdateWorkQueueDto
        {
            Name = item.Name,
            OrganizationUnitId = item.OrganizationUnitId,
            ProjectId = ProjectId,
            CategoryId = item.CategoryId,
            PriorityFilter = item.PriorityFilter,
            IsActive = item.IsActive
        };
        _priorityFilterValue = item.PriorityFilter?.ToString() ?? string.Empty;
        _close.Capture(EditSnapshot());
        _dialogOpen = true;
        return Task.CompletedTask;
    }

    private void OnPriorityFilterChanged(string? value)
    {
        _priorityFilterValue = value ?? string.Empty;
        _edit.PriorityFilter = string.IsNullOrWhiteSpace(_priorityFilterValue)
            ? null
            : Enum.Parse<TicketPriority>(_priorityFilterValue);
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
                await WorkQueueAppService.CreateAsync(new CreateWorkQueueDto
                {
                    Name = _edit.Name,
                    OrganizationUnitId = _edit.OrganizationUnitId,
                    ProjectId = ProjectId,
                    CategoryId = _edit.CategoryId,
                    PriorityFilter = _edit.PriorityFilter
                });
            }
            else
            {
                await WorkQueueAppService.UpdateAsync(_editId, _edit);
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

        await WorkQueueAppService.DeleteAsync(id);
        await Message.SuccessAsync(L["DeletedSuccessfully"]);
        await LoadAsync();
    }

    private bool IsDirty => _close.IsDirty(EditSnapshot());

    private string EditSnapshot() =>
        string.Join('|', _edit.Name, _edit.OrganizationUnitId, _priorityFilterValue, _edit.IsActive, _edit.CategoryId);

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
