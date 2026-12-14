namespace SufiChain.SufiPlatform.HelpDesk.LiveChat;

public static class LiveChatConsts
{
    public const string ModuleName = "SufiHelpDeskLiveChat";

    public const int MaxVisitorDisplayNameLength = 128;
    public const int MaxInboxNameLength = 128;
    public const int MaxInboxSlugLength = 128;
    public const int MaxEmbedTokenLength = 128;
    public const int MaxAllowedOriginLength = 512;
    public const int MaxAllowedOriginsCount = 32;
    public const int MaxOfferedLanguageLength = 32;
    public const int MaxOfferedLanguagesCount = 32;
    public const int MaxDefaultWorkspaceNameLength = 128;
    public const int MaxAiDeniedReasonLength = 256;

    public const int MaxWidgetColorLength = 32;
    public const int MaxWidgetIconUrlLength = 1024;
    public const int MaxWidgetEmojiLength = 16;
    public const int MaxWidgetLabelLength = 64;
    public const int MaxWidgetHeaderTitleLength = 128;
    public const int MaxWidgetStarterTextLength = 280;
    public const int MaxContactFormTitleLength = 128;
    public const int MaxContactFormHintLength = 280;
    public const int MaxWidgetFontFamilyLength = 256;
    public const int MaxWidgetCustomCssLength = 8000;
    public const int MaxWidgetOptionsJsonLength = 16000;
    public const int MaxVisitorRatingCommentLength = 1000;

    public const int DefaultQueueWaitWarnMinutes = 5;
    public const int DefaultPresenceHeartbeatSeconds = 30;
    public const int PresenceOfflineTimeoutSeconds = 90;
   public const int DefaultAutoHandoffToAiAfterMinutes = 0;

    /// <summary>
    /// Idle minutes after which a <c>HandoffMode.Waiting</c> session is
    /// auto-closed by the sweep worker (no operator ever claimed it, or it was returned
    /// to the queue and left idle). Tiered lower than active sessions because a waiting
    /// visitor receives no replies.
    /// </summary>
    public const int DefaultWaitingIdleCloseMinutes = 30;

    /// <summary>
    /// Idle hours after which an active (Operator/AI) session is auto-closed by the
    /// sweep worker. Active sessions are given a far longer grace period because the
    /// visitor may step away and return during a long support conversation.
    /// </summary>
    public const int DefaultActiveIdleCloseHours = 24;

    /// <summary>
    /// How often the <c>LiveChatSessionSweepWorker</c> runs, in minutes.
    /// </summary>
    public const int SweepWorkerPeriodMinutes = 5;

    /// <summary>
    /// Upper bound on the number of stale sessions a single sweep iteration (or admin
    /// bulk-close call) closes, to keep each transaction bounded.
    /// </summary>
    public const int SweepMaxResultCount = 200;

    /// <summary>
    /// Chat file structure key reused for LiveChat session attachments.
    /// LiveChat stores no attachments of its own; it reuses Chat + FileManager.
    /// </summary>
    public const string ChatAttachmentStructureKey = "ChatAttachments";

    /// <summary>
    /// Chat session extra-property key holding the culture the visitor widget was rendered in
    /// (for example <c>fa</c>). Read by the AI turn to localize the opening prompt.
    /// sufi-chain#386.
    /// </summary>
    public const string LiveChatVisitorCultureKey = "livechat.visitorCulture";

    /// <summary>Languages the public visitor page always offers, including when the inbox language step is off.</summary>
    public static readonly string[] VisitorPickerLanguages = ["fa", "en", "ar", "es"];
}
