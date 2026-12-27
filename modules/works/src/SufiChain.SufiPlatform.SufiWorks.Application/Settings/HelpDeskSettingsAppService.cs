using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Settings;
using Volo.Abp.Settings;
using Volo.Abp.Validation;

using SufiChain.SufiPlatform.SufiWorks.Permissions;

namespace SufiChain.SufiPlatform.SufiWorks.Settings;

/// <summary>Saves HelpDesk tenant settings through ABP setting management. Canned-response chunks stay on their record page.</summary>
[Authorize(HelpDeskPermissions.Settings.Manage)]
public class HelpDeskSettingsAppService : SufiApplicationService, IHelpDeskSettingsAppService
{
    private readonly ISettingProvider _settingProvider;
    private readonly ISettingManager _settingManager;

    public HelpDeskSettingsAppService(ISettingProvider settingProvider, ISettingManager settingManager)
    {
        _settingProvider = settingProvider;
        _settingManager = settingManager;
    }

    public virtual async Task<HelpDeskSettingsDto> GetAsync()
    {
        return new HelpDeskSettingsDto
        {
            DefaultAiHooshvareId = await _settingProvider.GetOrNullAsync(HelpDeskSettings.DefaultAiHooshvareId) ?? string.Empty,
            TicketNumberPrefix = await _settingProvider.GetOrNullAsync(HelpDeskSettings.TicketNumberPrefix) ?? "HD-",
            TicketNumberSequenceStart = await ReadIntAsync(HelpDeskSettings.TicketNumberSequenceStart, 1),
            LiveChatDefaultInboxId = await _settingProvider.GetOrNullAsync(HelpDeskSettings.LiveChatDefaultInboxId) ?? string.Empty,
            LiveChatAutoHandoffToAiAfterMinutes = await ReadIntAsync(HelpDeskSettings.LiveChatAutoHandoffToAiAfterMinutes, 0),
            LiveChatAllowOperatorSendDuringAiMode = await ReadBoolAsync(HelpDeskSettings.LiveChatAllowOperatorSendDuringAiMode, false),
            LiveChatQueueWaitWarnMinutes = await ReadIntAsync(HelpDeskSettings.LiveChatQueueWaitWarnMinutes, 5),
            LiveChatWaitingIdleCloseMinutes = await ReadIntAsync(HelpDeskSettings.LiveChatWaitingIdleCloseMinutes, 30),
            LiveChatPresenceHeartbeatSeconds = await ReadIntAsync(HelpDeskSettings.LiveChatPresenceHeartbeatSeconds, 30),
            TicketingRetentionClosedTicketDays = await ReadIntAsync(HelpDeskSettings.TicketingRetentionClosedTicketDays, 0),
            TicketingPostReplyToLinkedChat = await ReadBoolAsync(HelpDeskSettings.TicketingPostReplyToLinkedChat, false),
            KnowledgeBasePublishingRequireApproval = await ReadBoolAsync(HelpDeskSettings.KnowledgeBasePublishingRequireApproval, false)
        };
    }

    public virtual async Task UpdateAsync(HelpDeskSettingsDto input)
    {
        var prefix = input.TicketNumberPrefix?.Trim() ?? string.Empty;
        if (prefix.Length > 32)
        {
            throw Invalid(nameof(HelpDeskSettingsDto.TicketNumberPrefix), "Ticket number prefix must be 32 characters or fewer.");
        }

        RequireRange(input.TicketNumberSequenceStart, 1, 1_000_000_000, nameof(HelpDeskSettingsDto.TicketNumberSequenceStart), "Ticket sequence start must be at least 1.");
        RequireRange(input.LiveChatAutoHandoffToAiAfterMinutes, 0, 100_000, nameof(HelpDeskSettingsDto.LiveChatAutoHandoffToAiAfterMinutes), "Auto handoff minutes cannot be negative.");
        RequireRange(input.LiveChatQueueWaitWarnMinutes, 0, 100_000, nameof(HelpDeskSettingsDto.LiveChatQueueWaitWarnMinutes), "Queue wait warning minutes cannot be negative.");
        RequireRange(input.LiveChatWaitingIdleCloseMinutes, 0, 100_000, nameof(HelpDeskSettingsDto.LiveChatWaitingIdleCloseMinutes), "Abandoned waiting close minutes cannot be negative.");
        RequireRange(input.LiveChatPresenceHeartbeatSeconds, 0, 86_400, nameof(HelpDeskSettingsDto.LiveChatPresenceHeartbeatSeconds), "Presence heartbeat seconds must be between 0 and 86400.");
        RequireRange(input.TicketingRetentionClosedTicketDays, 0, 36_500, nameof(HelpDeskSettingsDto.TicketingRetentionClosedTicketDays), "Closed-ticket retention days cannot be negative.");

        await SetAsync(HelpDeskSettings.DefaultAiHooshvareId, NormalizeGuid(input.DefaultAiHooshvareId, nameof(HelpDeskSettingsDto.DefaultAiHooshvareId)));
        await SetAsync(HelpDeskSettings.TicketNumberPrefix, prefix);
        await SetAsync(HelpDeskSettings.TicketNumberSequenceStart, input.TicketNumberSequenceStart.ToString(CultureInfo.InvariantCulture));
        var defaultInbox = NormalizeGuid(input.LiveChatDefaultInboxId, nameof(HelpDeskSettingsDto.LiveChatDefaultInboxId));
        if (Guid.TryParse(defaultInbox, out var defaultInboxId))
        {
            var guard = LazyServiceProvider.LazyGetService<ILiveChatDefaultInboxGuard>();
            if (guard != null)
            {
                await guard.EnsureSelectableAsync(defaultInboxId);
            }
        }

        await SetAsync(HelpDeskSettings.LiveChatDefaultInboxId, defaultInbox);
        await SetAsync(HelpDeskSettings.LiveChatAutoHandoffToAiAfterMinutes, input.LiveChatAutoHandoffToAiAfterMinutes.ToString(CultureInfo.InvariantCulture));
        await SetAsync(HelpDeskSettings.LiveChatAllowOperatorSendDuringAiMode, input.LiveChatAllowOperatorSendDuringAiMode ? "true" : "false");
        await SetAsync(HelpDeskSettings.LiveChatQueueWaitWarnMinutes, input.LiveChatQueueWaitWarnMinutes.ToString(CultureInfo.InvariantCulture));
        await SetAsync(HelpDeskSettings.LiveChatWaitingIdleCloseMinutes, input.LiveChatWaitingIdleCloseMinutes.ToString(CultureInfo.InvariantCulture));
        await SetAsync(HelpDeskSettings.LiveChatPresenceHeartbeatSeconds, input.LiveChatPresenceHeartbeatSeconds.ToString(CultureInfo.InvariantCulture));
        await SetAsync(HelpDeskSettings.TicketingRetentionClosedTicketDays, input.TicketingRetentionClosedTicketDays.ToString(CultureInfo.InvariantCulture));
        await SetAsync(HelpDeskSettings.TicketingPostReplyToLinkedChat, input.TicketingPostReplyToLinkedChat ? "true" : "false");
        await SetAsync(HelpDeskSettings.KnowledgeBasePublishingRequireApproval, input.KnowledgeBasePublishingRequireApproval ? "true" : "false");
    }

    private static string? NormalizeGuid(string? value, string member)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (!Guid.TryParse(value.Trim(), out var id))
        {
            throw Invalid(member, "Enter a valid identifier or leave the field empty.");
        }

        return id.ToString("D");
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
