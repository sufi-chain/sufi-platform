using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.FileManager.Blazor.Public.Editors;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.Branding.Branding;

namespace SufiChain.SufiPlatform.Branding.Blazor.Settings;

/// <summary>
/// Tenant branding settings group. Reads/writes via <see cref="ITenantBrandingAppService"/>.
/// Implements <see cref="ISaveableSettingGroup"/> for centralized save from the settings footer.
/// </summary>
public partial class TenantBrandingSettingsGroup : BrandingComponentBase, IEditableSettingGroup
{
    private readonly SettingGroupEditor<UpdateTenantBrandingDto> _edits;

    public TenantBrandingSettingsGroup()
    {
        _edits = new SettingGroupEditor<UpdateTenantBrandingDto>(() => _settings, value => _settings = value ?? new UpdateTenantBrandingDto());
    }
    private static class LoadingKeys
    {
        public const string Load = "load";
        public const string Save = "save";
    }

    private ITenantBrandingAppService TenantBrandingAppService => LazyGetRequiredService(ref _tenantBrandingAppService);
    private ITenantBrandingAppService? _tenantBrandingAppService;

    private string _section = "identity";

    private UpdateTenantBrandingDto _settings = new();
    private FileGalleryDialogService? _fileGalleryDialogService;

    public bool IsSaving => IsOperationLoading(LoadingKeys.Save);

    public bool HasUnsavedChanges => _edits.HasUnsavedChanges;

    public event Action? EditStateChanged
    {
        add => _edits.Changed += value;
        remove => _edits.Changed -= value;
    }

    protected override void OnAfterRender(bool firstRender)
    {
        base.OnAfterRender(firstRender);
        _edits.Observe();
    }

    protected override void OnInitialized()
    {
        // The first paint is before OnAfterRenderAsync starts the read (#584).
        LoadingStates[LoadingKeys.Load] = true;
        try
        {
            _fileGalleryDialogService = ScopedServices.GetService<FileGalleryDialogService>();
        }
        catch (Exception exception) when (exception is ObjectDisposedException or InvalidOperationException)
        {
            _fileGalleryDialogService = null;
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (firstRender)
        {
            await LoadSettingsAsync();
        }
    }

    private Task LoadSettingsAsync() => ExecuteWithLoadingAsync(async () =>
    {
        var dto = await TenantBrandingAppService.GetAsync();
        _settings = new UpdateTenantBrandingDto
        {
            AppName = dto.AppName,
            LogoUrl = dto.LogoUrl,
            LogoReverseUrl = dto.LogoReverseUrl,
            Favicon = dto.Favicon,
            Copyright = dto.Copyright,
            AccountWelcomeMessage = dto.AccountWelcomeMessage,
            AccountBackgroundUrl = dto.AccountBackgroundUrl,
            ThemeColor = dto.ThemeColor,
            PanelLayout = dto.PanelLayout
        };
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
        await TenantBrandingAppService.UpdateAsync(_settings);
        _edits.Capture();
    }
}
