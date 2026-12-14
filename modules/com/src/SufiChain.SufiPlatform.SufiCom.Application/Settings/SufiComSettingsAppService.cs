using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Settings;
using SufiChain.SufiPlatform.SufiCom.Localization;
using Volo.Abp.Settings;
using Volo.Abp.Validation;

using SufiChain.SufiPlatform.SufiCom.Permissions;

namespace SufiChain.SufiPlatform.SufiCom.Settings;

/// <summary>Saves SufiCom retention and the default channel timeout. Channel records stay on their own pages.</summary>
[Authorize(SufiComPermissions.Admin.Settings.Manage)]
public class SufiComSettingsAppService : SufiApplicationService, ISufiComSettingsAppService
{
    private readonly ISettingProvider _settingProvider;
    private readonly ISettingManager _settingManager;

    public SufiComSettingsAppService(ISettingProvider settingProvider, ISettingManager settingManager)
    {
        LocalizationResource = typeof(SufiComResource);
        _settingProvider = settingProvider;
        _settingManager = settingManager;
    }

    public virtual async Task<SufiComSettingsDto> GetAsync()
    {
        return new SufiComSettingsDto
        {
            LogRetentionDays = await ReadIntAsync(SufiComSettings.LogRetentionDays, 90),
            DefaultTimeoutSeconds = await ReadIntAsync(SufiComSettings.DefaultTimeoutSeconds, 0)
        };
    }

    public virtual async Task UpdateAsync(SufiComSettingsDto input)
    {
        RequireRange(input.LogRetentionDays, 0, 3650, nameof(SufiComSettingsDto.LogRetentionDays), Text("Settings:SufiCom:LogRetentionDays:Invalid"));
        RequireRange(input.DefaultTimeoutSeconds, 0, 3600, nameof(SufiComSettingsDto.DefaultTimeoutSeconds), Text("Settings:SufiCom:DefaultTimeout:Invalid"));
        await SetAsync(SufiComSettings.LogRetentionDays, input.LogRetentionDays.ToString(CultureInfo.InvariantCulture));
        await SetAsync(SufiComSettings.DefaultTimeoutSeconds, input.DefaultTimeoutSeconds.ToString(CultureInfo.InvariantCulture));
    }

    private async Task<int> ReadIntAsync(string name, int fallback)
    {
        var raw = await _settingProvider.GetOrNullAsync(name);
        return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : fallback;
    }

    private async Task<bool> ReadBoolAsync(string name, bool fallback)
    {
        var raw = await _settingProvider.GetOrNullAsync(name);
        if (string.IsNullOrWhiteSpace(raw))
        {
            return fallback;
        }

        return string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase) || raw == "1";
    }

    private async Task SetAsync(string name, string? value)
    {
        await _settingManager.SetForTenantOrGlobalAsync(CurrentTenant.Id, name, value);
    }

    private string Text(string key)
    {
        // Section tests construct the service without the localization factory.
        if (LazyServiceProvider.LazyGetService<IStringLocalizerFactory>() == null)
        {
            return key;
        }

        return L[key].Value;
    }

    private static void RequireRange(int value, int min, int max, string member, string message)
    {
        if (value < min || value > max)
        {
            throw Invalid(member, message);
        }
    }

    private static AbpValidationException Invalid(string member, string message)
    {
        return new AbpValidationException(message, new List<ValidationResult>
        {
            new(message, new[] { member })
        });
    }
}
