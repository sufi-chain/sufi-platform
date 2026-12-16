using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Settings;
using Volo.Abp.Settings;
using Volo.Abp.Validation;

using SufiChain.SufiPlatform.SufiForms;
using SufiChain.SufiPlatform.SufiForms.Permissions;

namespace SufiChain.SufiPlatform.SufiForms.Settings;

/// <summary>Saves Forms tenant settings through ABP setting management. Existing definition defaults stay unchanged.</summary>
[Authorize(SufiFormsPermissions.Settings.Manage)]
public class FormsSettingsAppService : SufiApplicationService, IFormsSettingsAppService
{
    private readonly ISettingProvider _settingProvider;
    private readonly ISettingManager _settingManager;

    public FormsSettingsAppService(ISettingProvider settingProvider, ISettingManager settingManager)
    {
        _settingProvider = settingProvider;
        _settingManager = settingManager;
    }

    public virtual async Task<FormsSettingsDto> GetAsync()
    {
        return new FormsSettingsDto
        {
            MaxExportRows = await ReadIntAsync(SufiFormsSettings.MaxExportRows, SufiFormsConsts.DefaultMaxExportRows),
            MaxImportFileSizeBytes = await ReadLongAsync(SufiFormsSettings.MaxImportFileSizeBytes, SufiFormsConsts.DefaultMaxImportFileSizeBytes),
            AgentFillSessionIdleTimeout = await _settingProvider.GetOrNullAsync(SufiFormsSettings.AgentFillSessionIdleTimeout)
                ?? SufiFormsConsts.DefaultAgentFillSessionIdleTimeout,
            AgentFillEnabled = await ReadBoolAsync(SufiFormsSettings.AgentFillEnabled, false)
        };
    }

    public virtual async Task UpdateAsync(FormsSettingsDto input)
    {
        RequireRange(input.MaxExportRows, 1, 1_000_000, nameof(FormsSettingsDto.MaxExportRows), "Export row limit must be between 1 and 1000000.");
        if (input.MaxImportFileSizeBytes < 0 || input.MaxImportFileSizeBytes > 512L * 1024 * 1024)
        {
            throw Invalid(nameof(FormsSettingsDto.MaxImportFileSizeBytes), "Import file size must be between 0 and 512 MB.");
        }

        if (!TimeSpan.TryParse(input.AgentFillSessionIdleTimeout, CultureInfo.InvariantCulture, out var idle)
            || idle < TimeSpan.Zero
            || idle > TimeSpan.FromDays(7))
        {
            throw Invalid(nameof(FormsSettingsDto.AgentFillSessionIdleTimeout), "Agent fill idle timeout must be a time span from 0 to 7 days.");
        }

        await SetAsync(SufiFormsSettings.MaxExportRows, input.MaxExportRows.ToString(CultureInfo.InvariantCulture));
        await SetAsync(SufiFormsSettings.MaxImportFileSizeBytes, input.MaxImportFileSizeBytes.ToString(CultureInfo.InvariantCulture));
        await SetAsync(SufiFormsSettings.AgentFillSessionIdleTimeout, idle.ToString("c", CultureInfo.InvariantCulture));
        await SetAsync(SufiFormsSettings.AgentFillEnabled, input.AgentFillEnabled ? "true" : "false");
    }

    private async Task<long> ReadLongAsync(string name, long fallback)
    {
        var raw = await _settingProvider.GetOrNullAsync(name);
        return long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : fallback;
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
