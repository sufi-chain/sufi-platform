using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;


namespace SufiChain.SufiPlatform.SufiWorks.Settings;

public partial class HelpDeskSettingsGroup : HelpDeskComponentBase, IEditableSettingGroup
{
    private readonly SettingGroupEditor<HelpDeskSettingsDto> _edits;
    private IHelpDeskSettingsAppService AppService => LazyGetRequiredService(ref _appService);
    private IHelpDeskSettingsAppService? _appService;
    private string _section = "tickets";
    private HelpDeskSettingsDto _settings = new();
    private IReadOnlyList<LiveChatDefaultInboxChoiceDto> _inboxChoices = Array.Empty<LiveChatDefaultInboxChoiceDto>();
    private ILiveChatInboxAppService InboxAppService => LazyGetRequiredService(ref _inboxAppService);
    private ILiveChatInboxAppService? _inboxAppService;

    private bool SelectedInboxWarns =>
        Guid.TryParse(_settings.LiveChatDefaultInboxId, out var id) &&
        _inboxChoices.Any(choice => choice.Id == id && choice.WarnsAnonymousVisitorsSeeTeamOnly);

    public HelpDeskSettingsGroup()
    {
        
        _edits = new SettingGroupEditor<HelpDeskSettingsDto>(() => _settings, value => _settings = value ?? new HelpDeskSettingsDto());
    }

    private static class LoadingKeys
    {
        public const string Load = "load";
        public const string Save = "save";
    }

    public bool IsSaving => IsOperationLoading(LoadingKeys.Save);

    public bool HasUnsavedChanges => _edits.HasUnsavedChanges;

    public event Action? EditStateChanged
    {
        add => _edits.Changed += value;
        remove => _edits.Changed -= value;
    }

    protected override void OnInitialized()
    {
        LoadingStates[LoadingKeys.Load] = true;
    }

    protected override void OnAfterRender(bool firstRender)
    {
        base.OnAfterRender(firstRender);
        _edits.Observe();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (firstRender)
        {
            await LoadAsync();
        }
    }

    private Task LoadAsync() => ExecuteWithLoadingAsync(async () =>
    {
        _settings = await AppService.GetAsync();
        _inboxChoices = (await InboxAppService.GetDefaultInboxChoicesAsync()).Items;
        _edits.Capture();
    }, LoadingKeys.Load);

    public async Task SaveAsync()
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            await PersistAsync();
            await Notify.SuccessAsync(L["SettingsSavedSuccessfully"]);
        }, LoadingKeys.Save);
    }

    public Task<bool> TrySaveAsync() => TrySaveQuietlyAsync(PersistAsync, LoadingKeys.Save);

    public Task DiscardAsync()
    {
        ClearSaveFieldErrors();
        _edits.Restore();
        return InvokeAsync(StateHasChanged);
    }

    private async Task PersistAsync()
    {
        await AppService.UpdateAsync(_settings);
        _edits.Capture();
    }
}
