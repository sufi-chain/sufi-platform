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
public partial class SmsProviderConfiguration : SufiComComponentBase, IEditableSettingGroup
{
    private readonly SettingGroupEditor<SmsEditorState> _edits;
    private bool _loaded;

    public SmsProviderConfiguration()
    {
        _edits = new SettingGroupEditor<SmsEditorState>(ReadEditorState, WriteEditorState);
    }

    protected static class LoadingKeys
    {
        public const string Load = "load-config";
        public const string Save = "save-config";
        public const string Test = "test-config";
    }

    [Inject] protected ISmsProviderConfigurationAppService ConfigurationService { get; set; } = default!;

    protected List<SmsProviderInfoDto> AvailableProviders { get; set; } = new();
    protected SmsProviderConfigurationDto? CurrentConfiguration { get; set; }
    protected string SelectedProviderCode { get; set; } = string.Empty;
    protected SmsProviderInfoDto? SelectedProviderInfo { get; set; }
    protected bool IsEnabled { get; set; } = true;
    protected bool ShowMissingProviderBanner { get; set; }
    protected string MissingProviderCode { get; set; } = string.Empty;

    protected Dictionary<string, string> ProviderSettings { get; set; } = new();

    protected string TestPhoneNumber { get; set; } = string.Empty;
    protected string TestMessage { get; set; } = string.Empty;
    protected TestSmsResultDto? LastTestResult { get; set; }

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
                TestMessage = L["DefaultTestSmsMessage"];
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
            _loaded = true;
            _edits.Capture();
            return;
        }

        SelectedProviderCode = CurrentConfiguration.ProviderCode;
        IsEnabled = CurrentConfiguration.IsEnabled;
        SelectedProviderInfo = AvailableProviders.FirstOrDefault(p => p.ProviderCode == SelectedProviderCode);
        ShowMissingProviderBanner = !CurrentConfiguration.IsProviderInstalled
            && !string.IsNullOrWhiteSpace(CurrentConfiguration.ProviderCode);
        MissingProviderCode = CurrentConfiguration.ProviderCode;
        if (ShowMissingProviderBanner)
        {
            SelectedProviderCode = string.Empty;
            SelectedProviderInfo = null;
        }

        LoadSettingsFromExtraProperties(CurrentConfiguration);
        _loaded = true;
        _edits.Capture();
    }, LoadingKeys.Load);

    public virtual Task SaveAsync() => ExecuteWithLoadingAsync(async () =>
    {
        await PersistAsync();
        await Notify.SuccessAsync(L["Message:ConfigurationSaved"]);
    }, LoadingKeys.Save);

    public Task<bool> TrySaveAsync()
    {
        if (!_loaded || !_edits.HasUnsavedChanges)
        {
            return Task.FromResult(true);
        }

        if (!CanSave)
        {
            return Task.FromResult(false);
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
        var input = new UpdateSmsProviderConfigurationDto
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

    private SmsEditorState ReadEditorState() => new()
    {
        SelectedProviderCode = SelectedProviderCode,
        IsEnabled = IsEnabled,
        ProviderSettings = new Dictionary<string, string>(ProviderSettings)
    };

    private void WriteEditorState(SmsEditorState? value)
    {
        var state = value ?? new SmsEditorState();
        SelectedProviderCode = state.SelectedProviderCode ?? string.Empty;
        IsEnabled = state.IsEnabled;
        ProviderSettings = state.ProviderSettings ?? new Dictionary<string, string>();
    }

    private sealed class SmsEditorState
    {
        public string SelectedProviderCode { get; set; } = string.Empty;

        public bool IsEnabled { get; set; }

        public Dictionary<string, string> ProviderSettings { get; set; } = new();
    }

    protected virtual void OnProviderSelected(string providerCode)
    {
        SelectedProviderCode = providerCode;
        SelectedProviderInfo = AvailableProviders.FirstOrDefault(p => p.ProviderCode == providerCode);
        ShowMissingProviderBanner = false;
        ProviderSettings.Clear();
        LastTestResult = null;

        if (CurrentConfiguration != null && CurrentConfiguration.ProviderCode == providerCode)
        {
            LoadSettingsFromExtraProperties(CurrentConfiguration);
        }

        EnsureProviderSettingDefaults();
    }

    protected virtual void LoadSettingsFromExtraProperties(SmsProviderConfigurationDto config)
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

    protected virtual IReadOnlyList<string> GetVisibleCapabilities(SmsProviderInfoDto provider)
    {
        return provider.Capabilities
            .Where(capability =>
                !capability.Equals("Persian", StringComparison.OrdinalIgnoreCase) &&
                !capability.Equals("Unicode", StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    protected virtual Task TestProviderAsync() => RunProviderTestAsync(useOtpRoute: false);

    protected virtual Task TestOtpProviderAsync() => RunProviderTestAsync(useOtpRoute: true);

    protected virtual Task RunProviderTestAsync(bool useOtpRoute) => ExecuteWithLoadingAsync(async () =>
    {
        var input = new TestSmsProviderDto
        {
            ProviderCode = SelectedProviderCode,
            TestPhoneNumber = TestPhoneNumber,
            TestMessage = TestMessage,
            UseOtpRoute = useOtpRoute
        };

        foreach (var setting in ProviderSettings)
        {
            input.ExtraProperties[setting.Key] = setting.Value;
        }

        LastTestResult = await ConfigurationService.TestProviderAsync(input);

        // Keep the submitted provider, settings, phone, and message.
        // Reloading persisted configuration here resets an unconfigured provider under test.
        if (LastTestResult.Success)
        {
            await Notify.SuccessAsync(LastTestResult.Message);
        }
        else
        {
            await Notify.ErrorAsync(LastTestResult.Message);
        }
    }, LoadingKeys.Test);

    protected virtual string GetCurrentProviderDisplayName()
    {
        if (CurrentConfiguration == null || string.IsNullOrEmpty(CurrentConfiguration.ProviderCode))
        {
            return string.Empty;
        }

        var provider = AvailableProviders.FirstOrDefault(p => p.ProviderCode == CurrentConfiguration.ProviderCode);
        return provider?.DisplayName ?? CurrentConfiguration.ProviderCode;
    }
}
