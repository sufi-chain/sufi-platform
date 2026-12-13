using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Settings;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using Volo.Abp.Settings;
using Volo.Abp.Validation;

using SufiChain.SufiPlatform.SufiCMS.Permissions;

namespace SufiChain.SufiPlatform.SufiCMS.Settings;

/// <summary>Saves CMS tenant settings through ABP setting management.</summary>
[Authorize(CMSPermissions.Settings.Manage)]
public class CmsSettingsAppService : SufiApplicationService, ICmsSettingsAppService
{
    private readonly ISettingProvider _settingProvider;
    private readonly ISettingManager _settingManager;

    public CmsSettingsAppService(ISettingProvider settingProvider, ISettingManager settingManager)
    {
        LocalizationResource = typeof(SufiCMSResource);
        _settingProvider = settingProvider;
        _settingManager = settingManager;
    }

    public virtual async Task<CmsSettingsDto> GetAsync()
    {
        return new CmsSettingsDto
        {
            HooshvareSiteBuilder = await _settingProvider.GetOrNullAsync(CMSSettings.HooshvareSiteBuilder) ?? string.Empty,
            HooshvareWriter = await _settingProvider.GetOrNullAsync(CMSSettings.HooshvareWriter) ?? string.Empty,
            HooshvareSiteOps = await _settingProvider.GetOrNullAsync(CMSSettings.HooshvareSiteOps) ?? string.Empty,
            EngagementEnabled = await ReadBoolAsync(CMSSettings.EngagementEnabled, false),
            PublicHostTenantSites = await ReadBoolAsync(CMSSettings.PublicHostTenantSites, false)
        };
    }

    public virtual async Task UpdateAsync(CmsSettingsDto input)
    {
        await SetAsync(CMSSettings.HooshvareSiteBuilder, NormalizeName(input.HooshvareSiteBuilder, nameof(CmsSettingsDto.HooshvareSiteBuilder)));
        await SetAsync(CMSSettings.HooshvareWriter, NormalizeName(input.HooshvareWriter, nameof(CmsSettingsDto.HooshvareWriter)));
        await SetAsync(CMSSettings.HooshvareSiteOps, NormalizeName(input.HooshvareSiteOps, nameof(CmsSettingsDto.HooshvareSiteOps)));
        await SetAsync(CMSSettings.EngagementEnabled, input.EngagementEnabled ? "true" : "false");
        if (CurrentTenant.Id.HasValue)
        {
            return;
        }

        await _settingManager.SetGlobalAsync(
            CMSSettings.PublicHostTenantSites,
            input.PublicHostTenantSites ? "true" : "false");
    }

    private string? NormalizeName(string? value, string member)
    {
        var normalized = value?.Trim() ?? string.Empty;
        if (normalized.Length == 0)
        {
            return null;
        }

        if (normalized.Length > 128)
        {
            throw Invalid(member, L["Settings:Cms:HooshvareName:TooLong"].Value);
        }

        return normalized;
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
