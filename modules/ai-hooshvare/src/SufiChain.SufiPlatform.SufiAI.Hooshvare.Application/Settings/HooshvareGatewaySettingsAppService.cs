using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Settings;
using Volo.Abp.Settings;
using Volo.Abp.Validation;

using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Settings;

/// <summary>Saves the LLM gateway limits that have no settings page. User pins and web research stay elsewhere.</summary>
[Authorize(AIHooshvarePermissions.Settings)]
public class HooshvareGatewaySettingsAppService : SufiApplicationService, IHooshvareGatewaySettingsAppService
{
    private readonly ISettingProvider _settingProvider;
    private readonly ISettingManager _settingManager;

    public HooshvareGatewaySettingsAppService(ISettingProvider settingProvider, ISettingManager settingManager)
    {
        LocalizationResource = typeof(AIHooshvareResource);
        _settingProvider = settingProvider;
        _settingManager = settingManager;
    }

    public virtual async Task<HooshvareGatewaySettingsDto> GetAsync()
    {
        return new HooshvareGatewaySettingsDto
        {
            MaxAttempts = await ReadIntAsync(LlmGatewaySettings.MaxAttempts, 4),
            BaseDelayMs = await ReadIntAsync(LlmGatewaySettings.BaseDelayMs, 200),
            MaxDelayMs = await ReadIntAsync(LlmGatewaySettings.MaxDelayMs, 8000),
            RetryBudgetPercent = await ReadIntAsync(LlmGatewaySettings.RetryBudgetPercent, 10),
            BreakerErrorRatePercent = await ReadIntAsync(LlmGatewaySettings.BreakerErrorRatePercent, 50),
            BreakerMinimumSamples = await ReadIntAsync(LlmGatewaySettings.BreakerMinimumSamples, 4),
            BreakerWindow = await ReadIntAsync(LlmGatewaySettings.BreakerWindow, 8),
            BreakerOpenSeconds = await ReadIntAsync(LlmGatewaySettings.BreakerOpenSeconds, 30),
            MaxToolRounds = await ReadIntAsync(LlmGatewaySettings.MaxToolRounds, 10),
            MaxTurnSeconds = await ReadIntAsync(LlmGatewaySettings.MaxTurnSeconds, LlmGatewaySettings.DefaultMaxTurnSeconds)
        };
    }

    public virtual async Task UpdateAsync(HooshvareGatewaySettingsDto input)
    {
        RequireRange(input.MaxAttempts, 3, 5, nameof(HooshvareGatewaySettingsDto.MaxAttempts));
        RequireRange(input.BaseDelayMs, 0, 60_000, nameof(HooshvareGatewaySettingsDto.BaseDelayMs));
        RequireRange(input.MaxDelayMs, 0, 120_000, nameof(HooshvareGatewaySettingsDto.MaxDelayMs));
        RequireRange(input.RetryBudgetPercent, 0, 100, nameof(HooshvareGatewaySettingsDto.RetryBudgetPercent));
        RequireRange(input.BreakerErrorRatePercent, 1, 100, nameof(HooshvareGatewaySettingsDto.BreakerErrorRatePercent));
        RequireRange(input.BreakerMinimumSamples, 1, 100, nameof(HooshvareGatewaySettingsDto.BreakerMinimumSamples));
        RequireRange(input.BreakerWindow, 1, 100, nameof(HooshvareGatewaySettingsDto.BreakerWindow));
        RequireRange(input.BreakerOpenSeconds, 1, 3600, nameof(HooshvareGatewaySettingsDto.BreakerOpenSeconds));
        RequireRange(input.MaxToolRounds, 1, 50, nameof(HooshvareGatewaySettingsDto.MaxToolRounds));
        RequireRange(input.MaxTurnSeconds, 0, 3600, nameof(HooshvareGatewaySettingsDto.MaxTurnSeconds));

        if (CurrentTenant.Id.HasValue)
        {
            return;
        }

        await SetGlobalAsync(LlmGatewaySettings.MaxAttempts, input.MaxAttempts);
        await SetGlobalAsync(LlmGatewaySettings.BaseDelayMs, input.BaseDelayMs);
        await SetGlobalAsync(LlmGatewaySettings.MaxDelayMs, input.MaxDelayMs);
        await SetGlobalAsync(LlmGatewaySettings.RetryBudgetPercent, input.RetryBudgetPercent);
        await SetGlobalAsync(LlmGatewaySettings.BreakerErrorRatePercent, input.BreakerErrorRatePercent);
        await SetGlobalAsync(LlmGatewaySettings.BreakerMinimumSamples, input.BreakerMinimumSamples);
        await SetGlobalAsync(LlmGatewaySettings.BreakerWindow, input.BreakerWindow);
        await SetGlobalAsync(LlmGatewaySettings.BreakerOpenSeconds, input.BreakerOpenSeconds);
        await SetGlobalAsync(LlmGatewaySettings.MaxToolRounds, input.MaxToolRounds);
        await SetGlobalAsync(LlmGatewaySettings.MaxTurnSeconds, input.MaxTurnSeconds);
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

    private async Task SetGlobalAsync(string name, int value)
    {
        await _settingManager.SetGlobalAsync(name, value.ToString(CultureInfo.InvariantCulture));
    }

    private void RequireRange(int value, int min, int max, string member)
    {
        if (value < min || value > max)
        {
            throw Invalid(member, L["Hooshvare:NumberOutOfRange", min, max].Value);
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
