namespace SufiChain.SufiPlatform.SufiWorks.Options;

/// <summary>
/// Runtime cache of HelpDesk tenant settings.
/// </summary>
public class HelpDeskOptions
{
    public Guid? DefaultAiHooshvareId { get; set; }

    public string TicketNumberPrefix { get; set; } = "HD-";

    public int TicketNumberSequenceStart { get; set; } = 1;

    public Guid? LiveChatDefaultInboxId { get; set; }

    public int LiveChatAutoHandoffToAiAfterMinutes { get; set; }

    public bool LiveChatAllowOperatorSendDuringAiMode { get; set; }

    /// <summary>Stored for compatibility. Closed ticket history is not deleted from this value.</summary>
    public int TicketingRetentionClosedTicketDays { get; set; }

    public bool TicketingPostReplyToLinkedChat { get; set; }
}
