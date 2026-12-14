using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.SufiCom.Settings;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Settings;

public partial class SufiComSettingsGroup : SufiComComponentBase, IEditableSettingGroup
{
    private readonly SettingGroupEditor<SufiComSettingsDto> _edits;
    private ISufiComSettingsAppService AppService => LazyGetRequiredService(ref _appService);
    private ISufiComSettingsAppService? _appService;
    private SufiComSettingsDto _settings = new();

    public SufiComSettingsGroup()
    {
        
        _edits = new SettingGroupEditor<SufiComSettingsDto>(() => _settings, value => _settings = value ?? new SufiComSettingsDto());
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

    public Task<bool> TrySaveAsync()
    {
        if (!_edits.HasUnsavedChanges)
        {
            return Task.FromResult(true);
        }

        return TrySaveQuietlyAsync(PersistAsync, LoadingKeys.Save);
    }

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
