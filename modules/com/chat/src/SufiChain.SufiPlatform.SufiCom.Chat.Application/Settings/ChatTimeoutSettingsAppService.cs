using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Settings;
using Volo.Abp.Settings;
using Volo.Abp.Validation;

using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Settings;

/// <summary>
/// Saves chat wait, presence, and the optional assistant turn cap.
/// Zero is stored as configured. A zero turn cap arms no total deadline.
/// </summary>
[Authorize(ChatPermissions.Settings.Timeouts)]
public class ChatTimeoutSettingsAppService : ChatAppService, IChatTimeoutSettingsAppService
{
    private readonly ISettingProvider _settingProvider;
    private readonly ISettingManager _settingManager;

    public ChatTimeoutSettingsAppService(ISettingProvider settingProvider, ISettingManager settingManager)
    {
        _settingProvider = settingProvider;
        _settingManager = settingManager;
    }

    public virtual async Task<ChatTimeoutSettingsDto> GetAsync()
    {
        return new ChatTimeoutSettingsDto
        {
            ResponseWaitSeconds = await ReadIntAsync(ChatSettingNames.Ai.ResponseWaitSeconds, ChatSettingDefaults.AiResponseWaitSeconds),
            TurnTimeoutSeconds = await ReadIntAsync(ChatSettingNames.Ai.TurnTimeoutSeconds, ChatSettingDefaults.AiTurnTimeoutSeconds),
            TypingIndicatorTtlSeconds = await ReadIntAsync(ChatSettingNames.Realtime.TypingIndicatorTtlSeconds, 15),
            PresenceTtlSeconds = await ReadIntAsync(ChatSettingNames.Realtime.PresenceTtlSeconds, 60)
        };
    }

    public virtual async Task UpdateAsync(ChatTimeoutSettingsDto input)
    {
        RequireRange(input.ResponseWaitSeconds, 0, 86_400, nameof(ChatTimeoutSettingsDto.ResponseWaitSeconds), L["Settings:Chat:Timeouts:OutOfRange", L["Settings:Chat:ResponseWait"], 0, 86_400]);
        RequireRange(input.TurnTimeoutSeconds, 0, 86_400, nameof(ChatTimeoutSettingsDto.TurnTimeoutSeconds), L["Settings:Chat:Timeouts:OutOfRange", L["Settings:Chat:TurnTimeout"], 0, 86_400]);
        RequireRange(input.TypingIndicatorTtlSeconds, 0, 86_400, nameof(ChatTimeoutSettingsDto.TypingIndicatorTtlSeconds), L["Settings:Chat:Timeouts:OutOfRange", L["Settings:Chat:TypingTtl"], 0, 86_400]);
        RequireRange(input.PresenceTtlSeconds, 0, 86_400, nameof(ChatTimeoutSettingsDto.PresenceTtlSeconds), L["Settings:Chat:Timeouts:OutOfRange", L["Settings:Chat:PresenceTtl"], 0, 86_400]);
        await SetAsync(ChatSettingNames.Ai.ResponseWaitSeconds, input.ResponseWaitSeconds.ToString(CultureInfo.InvariantCulture));
        await SetAsync(ChatSettingNames.Ai.TurnTimeoutSeconds, input.TurnTimeoutSeconds.ToString(CultureInfo.InvariantCulture));
        await SetAsync(ChatSettingNames.Realtime.TypingIndicatorTtlSeconds, input.TypingIndicatorTtlSeconds.ToString(CultureInfo.InvariantCulture));
        await SetAsync(ChatSettingNames.Realtime.PresenceTtlSeconds, input.PresenceTtlSeconds.ToString(CultureInfo.InvariantCulture));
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
