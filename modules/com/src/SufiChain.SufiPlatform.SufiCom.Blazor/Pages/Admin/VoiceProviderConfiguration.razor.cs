using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.SufiCom.Configuration;
using SufiChain.SufiPlatform.SufiCom.Permissions;
using Volo.Abp.ObjectExtending;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Pages.Admin;

[Authorize(SufiComPermissions.Admin.Configuration.Manage)]
public partial class VoiceProviderConfiguration : SufiComComponentBase, IEditableSettingGroup
{
    private readonly SettingGroupEditor<VoiceEditorState> _edits;
    private bool _loaded;

    public VoiceProviderConfiguration()
    {
        _edits = new SettingGroupEditor<VoiceEditorState>(ReadEditorState, WriteEditorState);
    }

    protected static class LoadingKeys
    {
        public const string Load = "load-config";
        public const string Save = "save-config";
        public const string Test = "test-config";
    }

    [Inject] protected IVoiceProviderConfigurationAppService ConfigurationService { get; set; } = default!;

    protected List<VoiceProviderInfoDto> AvailableProviders { get; set; } = new();
    protected VoiceProviderConfigurationDto? CurrentConfiguration { get; set; }
    protected string SelectedProviderCode { get; set; } = string.Empty;
    protected VoiceProviderInfoDto? SelectedProviderInfo { get; set; }
    protected bool IsEnabled { get; set; } = true;

    protected Dictionary<string, string> ProviderSettings { get; set; } = new();

    protected string TestPhoneNumber { get; set; } = string.Empty;
    protected string TestMessage { get; set; } = string.Empty;
    protected TestVoiceResultDto? LastTestResult { get; set; }

    protected bool CanSave => HasRequiredSettings(requireTestPhone: false);

    protected bool CanTest => HasRequiredSettings(requireTestPhone: true);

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

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (firstRender)
        {
            if (string.IsNullOrWhiteSpace(TestMessage))
            {
                TestMessage = L["DefaultTestVoiceMessage"];
            }

            await LoadDataAsync();
        }
    }

    protected virtual Task LoadDataAsync() => ExecuteWithLoadingAsync(async () =>
    {
        AvailableProviders = await ConfigurationService.GetAvailableProvidersAsync();
        CurrentConfiguration = await ConfigurationService.GetConfigurationAsync();

        if (CurrentConfiguration == null)
        {
            IsEnabled = false;
            SelectedProviderCode = string.Empty;
            _loaded = true;
            _edits.Capture();
            return;
        }

        SelectedProviderCode = CurrentConfiguration.ProviderCode;
        IsEnabled = CurrentConfiguration.IsEnabled;
        SelectedProviderInfo = AvailableProviders.FirstOrDefault(p => p.ProviderCode == SelectedProviderCode);
        LoadSettingsFromExtraProperties(CurrentConfiguration);
        _loaded = true;
        _edits.Capture();
    }, LoadingKeys.Load);

    public virtual Task SaveAsync() => ExecuteWithLoadingAsync(async () =>
    {
        await PersistAsync();
        await Notify.SuccessAsync(L["Message:VoiceConfigurationSaved"]);
    }, LoadingKeys.Save);

    public Task<bool> TrySaveAsync()
    {
        if (!_loaded || !_edits.HasUnsavedChanges)
        {
            return Task.FromResult(true);
        }

        return TrySaveQuietlyAsync(PersistAsync, LoadingKeys.Save);
    }

    public Task DiscardAsync()
    {
        ClearSaveFieldErrors();
        _edits.Restore();
        SelectedProviderInfo = AvailableProviders.FirstOrDefault(p => p.ProviderCode == SelectedProviderCode);
        return InvokeAsync(StateHasChanged);
    }

    private async Task PersistAsync()
    {
        LastTestResult = null;
        if (!IsEnabled)
        {
            await ConfigurationService.DisableProviderAsync();
            if (CurrentConfiguration == null)
            {
                CurrentConfiguration = new VoiceProviderConfigurationDto();
            }

            CurrentConfiguration.IsEnabled = false;
            IsEnabled = false;
            _edits.Capture();
            return;
        }

        var input = new UpdateVoiceProviderConfigurationDto
        {
            ProviderCode = SelectedProviderCode,
            IsEnabled = IsEnabled
        };

        foreach (var setting in ProviderSettings)
        {
            input.ExtraProperties[setting.Key] = setting.Value;
        }

        CurrentConfiguration = await ConfigurationService.UpdateConfigurationAsync(input);
        _edits.Capture();
    }

    private VoiceEditorState ReadEditorState() => new()
    {
        SelectedProviderCode = SelectedProviderCode,
        IsEnabled = IsEnabled,
        ProviderSettings = new Dictionary<string, string>(ProviderSettings)
    };

    private void WriteEditorState(VoiceEditorState? value)
    {
        var state = value ?? new VoiceEditorState();
        SelectedProviderCode = state.SelectedProviderCode ?? string.Empty;
        IsEnabled = state.IsEnabled;
        ProviderSettings = state.ProviderSettings ?? new Dictionary<string, string>();
    }

    private sealed class VoiceEditorState
    {
        public string SelectedProviderCode { get; set; } = string.Empty;

        public bool IsEnabled { get; set; }

        public Dictionary<string, string> ProviderSettings { get; set; } = new();
    }

    protected virtual void OnProviderSelected(string providerCode)
    {
        SelectedProviderCode = providerCode;
        SelectedProviderInfo = AvailableProviders.FirstOrDefault(p => p.ProviderCode == providerCode);
        ProviderSettings.Clear();
        LastTestResult = null;

        if (CurrentConfiguration != null && CurrentConfiguration.ProviderCode == providerCode)
        {
            LoadSettingsFromExtraProperties(CurrentConfiguration);
        }

        EnsureProviderSettingDefaults();
    }

    protected virtual void LoadSettingsFromExtraProperties(VoiceProviderConfigurationDto config)
    {
        ProviderSettings.Clear();

        if (config.ExtraProperties == null || SelectedProviderInfo == null)
        {
            return;
        }

        var sensitiveKeys = new HashSet<string>(
            SelectedProviderInfo.RequiredSettings
                .Where(f => f.IsSensitive)
                .Select(f => f.Key));

        foreach (var prop in config.ExtraProperties)
        {
            if (!sensitiveKeys.Contains(prop.Key))
            {
                ProviderSettings[prop.Key] = prop.Value?.ToString() ?? string.Empty;
            }
        }

        EnsureProviderSettingDefaults();
    }

    protected virtual string GetSettingValue(string key)
    {
        if (!ProviderSettings.TryGetValue(key, out var value))
        {
            ProviderSettings[key] = string.Empty;
            return string.Empty;
        }

        return value;
    }

    protected virtual void SetSettingValue(string key, string? value)
    {
        ProviderSettings[key] = value ?? string.Empty;
    }

    protected virtual Expression<Func<string>> GetSettingValueExpression(string key)
    {
        return () => ProviderSettings[key];
    }

    protected virtual string? GetLocalizedText(string? localizationKey)
    {
        return string.IsNullOrWhiteSpace(localizationKey)
            ? null
            : L[localizationKey];
    }

    protected virtual string GetInputType(string? fieldType)
    {
        return string.IsNullOrWhiteSpace(fieldType) || fieldType.Equals("number", StringComparison.OrdinalIgnoreCase)
            ? "text"
            : fieldType;
    }

    protected virtual void EnsureProviderSettingDefaults()
    {
        if (SelectedProviderInfo == null)
        {
            return;
        }

        foreach (var field in SelectedProviderInfo.RequiredSettings)
        {
            if (!ProviderSettings.ContainsKey(field.Key))
            {
                ProviderSettings[field.Key] = field.DefaultValue ?? string.Empty;
            }
        }
    }

    protected virtual bool HasRequiredSettings(bool requireTestPhone)
    {
        if (string.IsNullOrEmpty(SelectedProviderCode) || SelectedProviderInfo == null)
        {
            return false;
        }

        if (requireTestPhone && string.IsNullOrWhiteSpace(TestPhoneNumber))
        {
            return false;
        }

        var hasStoredSensitive = CurrentConfiguration != null
            && CurrentConfiguration.ProviderCode == SelectedProviderCode
            && CurrentConfiguration.HasStoredSensitiveSettings;

        foreach (var field in SelectedProviderInfo.RequiredSettings.Where(f => f.IsRequired))
        {
            if (ProviderSettings.TryGetValue(field.Key, out var value) && !string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            if (field.IsSensitive && hasStoredSensitive)
            {
                continue;
            }

            return false;
        }

        return true;
    }

    protected virtual IReadOnlyList<string> GetVisibleCapabilities(VoiceProviderInfoDto provider)
    {
        return provider.Capabilities
            .Where(capability =>
                !capability.Equals("Persian", StringComparison.OrdinalIgnoreCase) &&
                !capability.Equals("Unicode", StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    protected virtual Task TestProviderAsync() => ExecuteWithLoadingAsync(async () =>
    {
        var input = new TestVoiceProviderDto
        {
            ProviderCode = SelectedProviderCode,
            TestPhoneNumber = TestPhoneNumber,
            TestMessage = TestMessage
        };

        foreach (var setting in ProviderSettings)
        {
            input.ExtraProperties[setting.Key] = setting.Value;
        }

        LastTestResult = await ConfigurationService.TestProviderAsync(input);

        if (LastTestResult.Success)
        {
            await Notify.SuccessAsync(LastTestResult.Message);
            await LoadDataAsync();
        }
        else
        {
            await Notify.ErrorAsync(LastTestResult.Message);
        }
    }, LoadingKeys.Test);
}
