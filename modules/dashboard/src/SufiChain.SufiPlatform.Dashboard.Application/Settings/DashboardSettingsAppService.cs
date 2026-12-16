using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Settings;
using Volo.Abp.Settings;
using Volo.Abp.Validation;

using SufiChain.SufiPlatform.Dashboard.Dashboard;
using SufiChain.SufiPlatform.Dashboard.Permissions;

namespace SufiChain.SufiPlatform.Dashboard.Settings;

/// <summary>Saves the dashboard cache window. Per-user shortcuts stay on their existing store.</summary>
[Authorize(DashboardPermissions.Settings.Manage)]
public class DashboardSettingsAppService : SufiApplicationService, IDashboardSettingsAppService
{
    private readonly ISettingProvider _settingProvider;
    private readonly ISettingManager _settingManager;

    public DashboardSettingsAppService(ISettingProvider settingProvider, ISettingManager settingManager)
    {
        _settingProvider = settingProvider;
        _settingManager = settingManager;
    }

    public virtual async Task<DashboardSettingsDto> GetAsync()
    {
        return new DashboardSettingsDto
        {
            CacheMinutes = await ReadIntAsync(DashboardSettings.CacheMinutes, 5),
            ShowStats = DashboardStatsVisibility.IsEnabled(
                await _settingProvider.GetOrNullAsync(DashboardSettings.ShowStats))
        };
    }

    public virtual async Task UpdateAsync(DashboardSettingsDto input)
    {
        RequireRange(input.CacheMinutes, 1, 1440, nameof(DashboardSettingsDto.CacheMinutes), "Cache minutes must be between 1 and 1440.");
        await SetAsync(DashboardSettings.CacheMinutes, input.CacheMinutes.ToString(CultureInfo.InvariantCulture));
        await SetAsync(DashboardSettings.ShowStats, input.ShowStats ? "true" : "false");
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
