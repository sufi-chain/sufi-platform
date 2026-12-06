using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.FileManager.Permissions;

namespace SufiChain.SufiPlatform.FileManager.Blazor.Settings;

public partial class FileManagerSettingsGroup : FileManagerComponentBase, IEditableSettingGroup
{
    private readonly HashSet<IEditableSettingGroup> _wired = new();

    private FileManagerGeneralSettingsGroup? _generalSettingsGroup;
    private FileManagerStorageSettingsGroup? _storageSettingsGroup;
    private FileManagerArchivingSettingsGroup? _archivingSettingsGroup;
    private bool _hasGeneralSettingsPermission;
    private bool _hasStorageSettingsPermission;
    private bool _hasArchivingPermission;
    private string _section = "general";
    private bool _sectionReady;

    [Inject]
    private NavigationManager NavigationManager { get; set; } = default!;

    [Inject]
    private IJSRuntime JsRuntime { get; set; } = default!;

    private bool ShowSwitch =>
        (_hasGeneralSettingsPermission ? 1 : 0)
        + (_hasStorageSettingsPermission ? 1 : 0)
        + (_hasArchivingPermission ? 1 : 0) > 1;

    private string Section
    {
        get => _section;
        set
        {
            if (string.Equals(_section, value, StringComparison.Ordinal))
            {
                return;
            }

            _section = value;
            if (_sectionReady)
            {
                RememberSection();
            }
        }
    }

    public bool IsSaving =>
        _generalSettingsGroup?.IsSaving == true ||
        _storageSettingsGroup?.IsSaving == true ||
        _archivingSettingsGroup?.IsSaving == true;

    public bool HasUnsavedChanges =>
        _generalSettingsGroup?.HasUnsavedChanges == true ||
        _storageSettingsGroup?.HasUnsavedChanges == true ||
        _archivingSettingsGroup?.HasUnsavedChanges == true;

    public event Action? EditStateChanged;

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();

        _hasGeneralSettingsPermission = await IsGrantedAsync(FileManagerPermissions.Settings.Default);
        _hasStorageSettingsPermission = await IsGrantedAsync(FileManagerPermissions.StorageSettings.Manage);
        _hasArchivingPermission = await IsGrantedAsync(FileManagerPermissions.ArchivingSettings.Manage);

        var requested = SettingsSectionLink.ReadTab(NavigationManager.Uri);
        if (IsSectionVisible(requested))
        {
            _section = requested!;
        }
        else if (_hasGeneralSettingsPermission)
        {
            _section = "general";
        }
        else if (_hasStorageSettingsPermission)
        {
            _section = "storage";
        }
        else
        {
            _section = "archive";
        }

        _sectionReady = true;
    }

    protected override void OnAfterRender(bool firstRender)
    {
        base.OnAfterRender(firstRender);
        Watch(_generalSettingsGroup);
        Watch(_storageSettingsGroup);
        Watch(_archivingSettingsGroup);
    }

    public async Task SaveAsync()
    {
        if (_generalSettingsGroup != null)
        {
            await _generalSettingsGroup.SaveAsync();
        }

        if (_storageSettingsGroup != null)
        {
            await _storageSettingsGroup.SaveAsync();
        }

        if (_archivingSettingsGroup != null)
        {
            await _archivingSettingsGroup.SaveAsync();
        }
    }

    public async Task<bool> TrySaveAsync()
    {
        var saved = true;
        saved &= await TrySaveChildAsync(_generalSettingsGroup);
        saved &= await TrySaveChildAsync(_storageSettingsGroup);
        saved &= await TrySaveChildAsync(_archivingSettingsGroup);
        return saved;
    }

    public async Task DiscardAsync()
    {
        if (_generalSettingsGroup != null)
        {
            await _generalSettingsGroup.DiscardAsync();
        }

        if (_storageSettingsGroup != null)
        {
            await _storageSettingsGroup.DiscardAsync();
        }

        if (_archivingSettingsGroup != null)
        {
            await _archivingSettingsGroup.DiscardAsync();
        }
    }

    private bool IsSectionVisible(string? section) => section switch
    {
        "general" => _hasGeneralSettingsPermission,
        "storage" => _hasStorageSettingsPermission,
        "archive" => _hasArchivingPermission,
        _ => false
    };

    private void RememberSection()
    {
        if (!IsSectionVisible(_section))
        {
            return;
        }

        _ = ReplaceSectionUrlAsync(_section);
    }

    private async Task ReplaceSectionUrlAsync(string section)
    {
        try
        {
            await JsRuntime.InvokeVoidAsync("SufiBlazor.settingsLayout.replaceQuery", SettingsSectionLink.TabParameter, section);
        }
        catch (Exception ex) when (ex is JSException or InvalidOperationException)
        {
        }
    }

    private void Watch(IEditableSettingGroup? editor)
    {
        if (editor == null || !_wired.Add(editor))
        {
            return;
        }

        editor.EditStateChanged += OnChildEditStateChanged;
    }

    private void OnChildEditStateChanged() => EditStateChanged?.Invoke();

    private static async Task<bool> TrySaveChildAsync(IEditableSettingGroup? editor)
    {
        if (editor == null)
        {
            return true;
        }

        return await editor.TrySaveAsync();
    }
}
