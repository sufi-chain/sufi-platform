using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Priority;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.PriorityRules;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Pages.Admin;

public partial class PriorityRules : TicketingComponentBase
{
    private static class LoadingKeys
    {
        public const string Load = "load";
        public const string Save = "save";
    }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;

    private IPriorityRuleAppService PriorityRuleAppService => LazyGetRequiredService(ref _priorityRuleAppService);
    private IPriorityRuleAppService? _priorityRuleAppService;

    private IReadOnlyList<PriorityRuleDto> _items = Array.Empty<PriorityRuleDto>();
    private bool _dialogOpen;
    private readonly SettingsDialogClose _close = new();
    private bool _isCreate;
    private Guid _editId;
    private UpdatePriorityRuleDto _edit = new();

    protected override async Task OnInitializedAsync()
    {
        if (!HelpDeskEmbedded)
        {
            PageLayout.Title = L["Menu:TicketingPriorityRules"];
        }
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            var result = await PriorityRuleAppService.GetListAsync(new GetPriorityRulesInput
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
        _edit = new UpdatePriorityRuleDto
        {
            ProjectId = null,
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
            ProjectId = null
        };
        _close.Capture(EditSnapshot());
        _dialogOpen = true;
        return Task.CompletedTask;
    }

    private async Task SaveAsync()
    {
        _edit.ProjectId = null;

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
                    ProjectId = null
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

    private async Task RefreshAsync()
    {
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
