using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.SufiCom.Blazor.Pages.Admin;
using SufiChain.SufiPlatform.SufiCom.Features;
using SufiChain.SufiPlatform.SufiCom.Permissions;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Settings;

public partial class CommunicationsSettingsGroup : SufiComComponentBase, IEditableSettingGroup
{
    private readonly HashSet<IEditableSettingGroup> _wired = new();
    private readonly List<string> _tabs = new();

    private EmailChannelConfiguration? _email;
    private TicketEmailConfiguration? _ticketEmail;
    private SmsProviderConfiguration? _sms;
    private VoiceProviderConfiguration? _voice;
    private SufiComSettingsGroup? _retention;
    private string? _activeTab;
    private bool _tabsReady;

    [Inject]
    protected NavigationManager NavigationManager { get; set; } = default!;

    [Inject]
    protected IJSRuntime JsRuntime { get; set; } = default!;

    [Inject]
    protected IFeatureChecker FeatureChecker { get; set; } = default!;

    private string? ActiveTab
    {
        get => _activeTab;
        set
        {
            if (string.Equals(_activeTab, value, StringComparison.Ordinal))
            {
                return;
            }

            _activeTab = value;
            if (_tabsReady)
            {
                RememberTab();
            }
        }
    }

    public bool IsSaving =>
        _email?.IsSaving == true || _ticketEmail?.IsSaving == true || _sms?.IsSaving == true
        || _voice?.IsSaving == true || _retention?.IsSaving == true;

    public bool HasUnsavedChanges =>
        _email?.HasUnsavedChanges == true || _ticketEmail?.HasUnsavedChanges == true
        || _sms?.HasUnsavedChanges == true || _voice?.HasUnsavedChanges == true
        || _retention?.HasUnsavedChanges == true;

    public event Action? EditStateChanged;

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();

        var canConfigure = await AuthorizationService.IsGrantedAsync(SufiComPermissions.Admin.Configuration.Manage);
        if (canConfigure && await FeatureChecker.IsEnabledAsync(SufiComFeatures.Names.EmailChannel))
        {
            _tabs.Add(CommunicationsSettingsSection.EmailTab);
            _tabs.Add(CommunicationsSettingsSection.TicketEmailTab);
        }

        if (canConfigure && await FeatureChecker.IsEnabledAsync(SufiComFeatures.Names.Sms))
        {
            _tabs.Add(CommunicationsSettingsSection.SmsTab);
        }

        if (canConfigure && await FeatureChecker.IsEnabledAsync(SufiComFeatures.Names.VoiceChannel))
        {
            _tabs.Add(CommunicationsSettingsSection.VoiceTab);
        }

        if (await AuthorizationService.IsGrantedAsync(SufiComPermissions.Admin.Settings.Manage))
        {
            _tabs.Add(CommunicationsSettingsSection.RetentionTab);
        }

        var requested = SettingsSectionLink.ReadTab(NavigationManager.Uri);
        var index = requested == null ? -1 : _tabs.FindIndex(tab => tab.Equals(requested, StringComparison.OrdinalIgnoreCase));
        _activeTab = index < 0 ? _tabs.FirstOrDefault() : _tabs[index];
        _tabsReady = true;
    }

    protected override void OnAfterRender(bool firstRender)
    {
        base.OnAfterRender(firstRender);
        Watch(_email);
        Watch(_ticketEmail);
        Watch(_sms);
        Watch(_voice);
        Watch(_retention);
    }

    public async Task SaveAsync()
    {
        if (_email != null)
        {
            await _email.SaveAsync();
        }

        if (_ticketEmail != null)
        {
            await _ticketEmail.SaveAsync();
        }

        if (_sms != null)
        {
            await _sms.SaveAsync();
        }

        if (_voice != null)
        {
            await _voice.SaveAsync();
        }

        if (_retention != null)
        {
            await _retention.SaveAsync();
        }
    }

    public async Task<bool> TrySaveAsync()
    {
        var saved = true;
        saved &= await TrySaveChildAsync(_email);
        saved &= await TrySaveChildAsync(_ticketEmail);
        saved &= await TrySaveChildAsync(_sms);
        saved &= await TrySaveChildAsync(_voice);
        saved &= await TrySaveChildAsync(_retention);
        return saved;
    }

    public async Task DiscardAsync()
    {
        if (_email != null)
        {
            await _email.DiscardAsync();
        }

        if (_ticketEmail != null)
        {
            await _ticketEmail.DiscardAsync();
        }

        if (_sms != null)
        {
            await _sms.DiscardAsync();
        }

        if (_voice != null)
        {
            await _voice.DiscardAsync();
        }

        if (_retention != null)
        {
            await _retention.DiscardAsync();
        }
    }

    private void RememberTab()
    {
        if (string.IsNullOrEmpty(_activeTab) || !_tabs.Contains(_activeTab))
        {
            return;
        }

        // NavigateTo raises a location change, and the panel shell reloads on that.
        // Write the tab onto the current address bar instead of routing again.
        _ = ReplaceTabUrlAsync(_activeTab);
    }

    private async Task ReplaceTabUrlAsync(string tab)
    {
        try
        {
            await JsRuntime.InvokeVoidAsync("SufiBlazor.settingsLayout.replaceQuery", SettingsSectionLink.TabParameter, tab);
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
