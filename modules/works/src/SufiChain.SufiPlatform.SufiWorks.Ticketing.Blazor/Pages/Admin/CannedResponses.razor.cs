using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.CannedResponses;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Pages.Admin;

public partial class CannedResponses : TicketingComponentBase
{
    private static class LoadingKeys
    {
        public const string Load = "load";
        public const string Save = "save";
    }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;

    private ICannedResponseAppService CannedResponseAppService => LazyGetRequiredService(ref _cannedResponseAppService);
    private ICannedResponseAppService? _cannedResponseAppService;

    private IReadOnlyList<CannedResponseDto> _items = Array.Empty<CannedResponseDto>();
    private bool _dialogOpen;
    private readonly SettingsDialogClose _close = new();
    private bool _isCreate;
    private Guid _editId;
    private UpdateCannedResponseDto _edit = new();

    protected override async Task OnInitializedAsync()
    {
        if (!HelpDeskEmbedded)
        {
            PageLayout.Title = L["Menu:TicketingCannedResponses"];
        }
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            _items = await CannedResponseAppService.GetListAsync();
        }, LoadingKeys.Load);
    }

    private Task OpenCreateAsync()
    {
        _isCreate = true;
        _editId = Guid.Empty;
        _edit = new UpdateCannedResponseDto();
        _close.Capture(EditSnapshot());
        _dialogOpen = true;
        return Task.CompletedTask;
    }

    private Task OpenEditAsync(CannedResponseDto item)
    {
        _isCreate = false;
        _editId = item.Id;
        _edit = new UpdateCannedResponseDto
        {
            Title = item.Title,
            Body = item.Body,
            Shortcut = item.Shortcut
        };
        _close.Capture(EditSnapshot());
        _dialogOpen = true;
        return Task.CompletedTask;
    }

    private async Task SaveAsync()
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            if (_isCreate)
            {
                await CannedResponseAppService.CreateAsync(new CreateCannedResponseDto
                {
                    Title = _edit.Title,
                    Body = _edit.Body,
                    Shortcut = _edit.Shortcut
                });
            }
            else
            {
                await CannedResponseAppService.UpdateAsync(_editId, _edit);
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

        await CannedResponseAppService.DeleteAsync(id);
        await Message.SuccessAsync(L["DeletedSuccessfully"]);
        await LoadAsync();
    }

    private async Task RefreshAsync()
    {
        await LoadAsync();
    }

    private bool IsDirty => _close.IsDirty(EditSnapshot());

    private string EditSnapshot() =>
        string.Join('|', _edit.Title, _edit.Shortcut, _edit.Body);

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
