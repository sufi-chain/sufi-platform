using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Priority;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.PriorityRules;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Components.ProjectSettings;

public partial class TicketingPriorityRulesTab
{
    private static class LoadingKeys
    {
        public const string Load = "load-priority";
        public const string Save = "save-priority";
    }

    [Parameter] public Guid ProjectId { get; set; }

    private IPriorityRuleAppService PriorityRuleAppService => LazyGetRequiredService(ref _priorityRuleAppService);
    private IPriorityRuleAppService? _priorityRuleAppService;

    private IReadOnlyList<PriorityRuleDto> _items = Array.Empty<PriorityRuleDto>();
    private bool _loaded;
    private bool _loadFailed;
    private bool _dialogOpen;
    private readonly SettingsDialogClose _close = new();
    private bool _isCreate;
    private Guid _editId;
    private UpdatePriorityRuleDto _edit = new();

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
            var result = await PriorityRuleAppService.GetListAsync(new GetPriorityRulesInput
            {
                ProjectId = ProjectId,
                MaxResultCount = 1000,
                SkipCount = 0,
                Sorting = "Order"
            });
            _items = result.Items;
        }
        catch (Exception exception)
        {
            failed = true;
            Logger.LogWarning(exception, "Priority rules could not be loaded for {ProjectId}.", ProjectId);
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
        _edit = new UpdatePriorityRuleDto
        {
            ProjectId = ProjectId,
            Condition = PriorityRuleCondition.VipRequester,
            ResultPriority = TicketPriority.Normal,
            IsActive = true
        };
        _close.Capture(EditSnapshot());
        _dialogOpen = true;
        return Task.CompletedTask;
    }

    private Task OpenEditAsync(PriorityRuleDto item)
    {
        _isCreate = false;
        _editId = item.Id;
        _edit = new UpdatePriorityRuleDto
        {
            Name = item.Name,
            Condition = item.Condition,
            MatchValue = item.MatchValue,
            ResultPriority = item.ResultPriority,
            Order = item.Order,
            IsActive = item.IsActive,
            ProjectId = ProjectId
        };
        _close.Capture(EditSnapshot());
        _dialogOpen = true;
        return Task.CompletedTask;
    }

    private async Task SaveAsync()
    {
        _edit.ProjectId = ProjectId;

        await ExecuteWithLoadingAsync(async () =>
        {
            if (_isCreate)
            {
                await PriorityRuleAppService.CreateAsync(new CreatePriorityRuleDto
                {
                    Name = _edit.Name,
                    Condition = _edit.Condition,
                    MatchValue = _edit.MatchValue,
                    ResultPriority = _edit.ResultPriority,
                    Order = _edit.Order,
                    ProjectId = ProjectId
                });
            }
            else
            {
                await PriorityRuleAppService.UpdateAsync(_editId, _edit);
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

        await PriorityRuleAppService.DeleteAsync(id);
        await Message.SuccessAsync(L["DeletedSuccessfully"]);
        await LoadAsync();
    }

    private bool IsDirty => _close.IsDirty(EditSnapshot());

    private string EditSnapshot() =>
        string.Join('|', _edit.Name, _edit.Condition, _edit.MatchValue, _edit.ResultPriority, _edit.Order, _edit.IsActive);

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
