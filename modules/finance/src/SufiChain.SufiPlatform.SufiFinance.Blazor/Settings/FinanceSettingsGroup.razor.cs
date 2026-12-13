using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.SufiFinance.Blazor;

namespace SufiChain.SufiPlatform.SufiFinance.Settings;

public partial class FinanceSettingsGroup : SufiFinanceComponentBase, IEditableSettingGroup
{
    private readonly SettingGroupEditor<FinanceSettingsDto> _edits;
    private IFinanceSettingsAppService FinanceSettingsAppService => LazyGetRequiredService(ref _financeSettingsAppService);
    private IFinanceSettingsAppService? _financeSettingsAppService;
    private FinanceSettingsDto _settings = new();

    public FinanceSettingsGroup()
    {
        _edits = new SettingGroupEditor<FinanceSettingsDto>(() => _settings, value => _settings = value ?? new FinanceSettingsDto());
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
        _settings = await FinanceSettingsAppService.GetAsync();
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
        await FinanceSettingsAppService.UpdateAsync(_settings);
        _edits.Capture();
    }

    /// <summary>
    /// The save bar reads dirty state while this edit is rendering. Observing after the
    /// render leaves Save disabled for the same input that changed the rate.
    /// </summary>
    private void OnUsdToIrrRateEdited() => _edits.Observe();
}
