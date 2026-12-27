using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.Settings;

public class HelpDeskSettingsDto
{
    public string DefaultAiHooshvareId { get; set; } = string.Empty;
    public string TicketNumberPrefix { get; set; } = string.Empty;
    public int TicketNumberSequenceStart { get; set; }
    public string LiveChatDefaultInboxId { get; set; } = string.Empty;
    public int LiveChatAutoHandoffToAiAfterMinutes { get; set; }
    public bool LiveChatAllowOperatorSendDuringAiMode { get; set; }
    public int LiveChatQueueWaitWarnMinutes { get; set; }
    public int LiveChatWaitingIdleCloseMinutes { get; set; } = 30;
    public int LiveChatPresenceHeartbeatSeconds { get; set; }
    public int TicketingRetentionClosedTicketDays { get; set; }
    public bool TicketingPostReplyToLinkedChat { get; set; }

    /// <summary>
    /// When true, an editor's save of a published article stays a draft until a publisher releases it.
    /// Default false.
    /// </summary>
    public bool KnowledgeBasePublishingRequireApproval { get; set; }
}

public interface IHelpDeskSettingsAppService : IApplicationService
{
    Task<HelpDeskSettingsDto> GetAsync();
    Task UpdateAsync(HelpDeskSettingsDto input);
}
