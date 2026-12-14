namespace SufiChain.SufiPlatform.HelpDesk.Settings;

/// <summary>
/// HelpDesk tenant setting names.
/// </summary>
public static class HelpDeskSettings
{
    public const string GroupName = "SufiHelpDesk";

    public const string DefaultAiHooshvareId = GroupName + ".DefaultAiHooshvareId";

    public const string TicketNumberPrefix = GroupName + ".TicketNumberPrefix";

    public const string TicketNumberSequenceStart = GroupName + ".TicketNumberSequenceStart";

    public const string LiveChatDefaultInboxId = GroupName + ".LiveChat.DefaultInboxId";

    public const string LiveChatAutoHandoffToAiAfterMinutes = GroupName + ".LiveChat.AutoHandoffToAiAfterMinutes";

    public const string LiveChatAllowOperatorSendDuringAiMode = GroupName + ".LiveChat.AllowOperatorSendDuringAiMode";

    public const string LiveChatQueueWaitWarnMinutes = GroupName + ".LiveChat.QueueWaitWarnMinutes";

    public const string LiveChatWaitingIdleCloseMinutes = GroupName + ".LiveChat.WaitingIdleCloseMinutes";

    public const string LiveChatPresenceHeartbeatSeconds = GroupName + ".LiveChat.Presence.HeartbeatSeconds";

    public const string TicketingRetentionClosedTicketDays = GroupName + ".Ticketing.Retention.ClosedTicketDays";

    public const string TicketingPostReplyToLinkedChat = GroupName + ".Ticketing.PostReplyToLinkedChat";

    /// <summary>
    /// When true, an edit of a published article stays off the public page until someone with Publish releases it.
    /// </summary>
    public const string KnowledgeBasePublishingRequireApproval = GroupName + ".KnowledgeBase.Publishing.RequireApproval";

    /// <summary>
    /// Hidden tenant settings that store the canned-response catalog.
    /// Each value stays within the settings column limit (2000 on Oracle, 2048 elsewhere).
    /// </summary>
    public const int TicketingCannedResponsesChunkCount = 8;

    public const int TicketingCannedResponsesChunkLength = 2000;

    public static string TicketingCannedResponsesChunk(int index)
    {
        if (index < 0 || index >= TicketingCannedResponsesChunkCount)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        return GroupName + ".Ticketing.CannedResponses.Chunk" + index.ToString();
    }
}
