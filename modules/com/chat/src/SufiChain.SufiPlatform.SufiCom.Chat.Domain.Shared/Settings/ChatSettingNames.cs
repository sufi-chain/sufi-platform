namespace SufiChain.SufiPlatform.SufiCom.Chat.Settings;

public static class ChatSettingNames
{
    public static class General
    {
        public const string EnableFileAttachments = "Chat.General.EnableFileAttachments";

        /// <summary>Open assistant sessions with no messages older than this many minutes are closed. Default 60.</summary>
        public const string EmptyAssistantSessionMinutes = "Chat.General.EmptyAssistantSessionMinutes";
    }

    public static class Attachments
    {
        public const string EnableLocationSharing = "Chat.Attachments.EnableLocationSharing";
        public const string EnableVoiceMessages = "Chat.Attachments.EnableVoiceMessages";
        public const string MaxFilesPerMessage = "Chat.Attachments.MaxFilesPerMessage";
        public const string MaxVoiceRecordingSeconds = "Chat.Attachments.MaxVoiceRecordingSeconds";
        public const string AllowedFileTypes = "Chat.Attachments.AllowedFileTypes";
        public const string EnableOperatorGallery = "Chat.Attachments.EnableOperatorGallery";
    }

    public static class Usage
    {
        public static class PublicAnonymous
        {
            public const string MaxSessionsPerUserPerDay = "Chat.Usage.PublicAnonymous.MaxSessionsPerUserPerDay";
            public const string MaxMessagesPerSession = "Chat.Usage.PublicAnonymous.MaxMessagesPerSession";
            public const string MaxAttachmentsPerSession = "Chat.Usage.PublicAnonymous.MaxAttachmentsPerSession";
            public const string MaxAttachmentBytesPerSession = "Chat.Usage.PublicAnonymous.MaxAttachmentBytesPerSession";
            public const string EnableIpGuard = "Chat.Usage.PublicAnonymous.EnableIpGuard";
            public const string MaxSessionsPerIpPerDay = "Chat.Usage.PublicAnonymous.MaxSessionsPerIpPerDay";
            public const string MaxMessagesPerIpPerDay = "Chat.Usage.PublicAnonymous.MaxMessagesPerIpPerDay";
            public const string MaxAiSessionsPerIpPerHour = "Chat.Usage.PublicAnonymous.MaxAiSessionsPerIpPerHour";
            public const string MaxMessagesBeforeSignupRequired = "Chat.Usage.PublicAnonymous.MaxMessagesBeforeSignupRequired";
            public const string MaxAiQuestionsBeforeSignupRequired = "Chat.Usage.PublicAnonymous.MaxAiQuestionsBeforeSignupRequired";
            public const string LimitExceededAction = "Chat.Usage.PublicAnonymous.LimitExceededAction";
        }

        public static class PublicAuthenticated
        {
            public const string MaxSessionsPerUserPerDay = "Chat.Usage.PublicAuthenticated.MaxSessionsPerUserPerDay";
            public const string MaxMessagesPerSession = "Chat.Usage.PublicAuthenticated.MaxMessagesPerSession";
            public const string MaxAttachmentsPerSession = "Chat.Usage.PublicAuthenticated.MaxAttachmentsPerSession";
            public const string MaxAttachmentBytesPerSession = "Chat.Usage.PublicAuthenticated.MaxAttachmentBytesPerSession";
            public const string LimitExceededAction = "Chat.Usage.PublicAuthenticated.LimitExceededAction";
        }

        public static class Internal
        {
            public const string MaxSessionsPerUserPerDay = "Chat.Usage.Internal.MaxSessionsPerUserPerDay";
            public const string MaxMessagesPerSession = "Chat.Usage.Internal.MaxMessagesPerSession";
            public const string MaxAttachmentsPerSession = "Chat.Usage.Internal.MaxAttachmentsPerSession";
            public const string MaxAttachmentBytesPerSession = "Chat.Usage.Internal.MaxAttachmentBytesPerSession";
            public const string LimitExceededAction = "Chat.Usage.Internal.LimitExceededAction";
        }

        public static class GlobalFloor
        {
            public const string MaxMessagesPerSession = "Chat.Usage.GlobalFloor.MaxMessagesPerSession";
            public const string MaxAttachmentBytesPerSession = "Chat.Usage.GlobalFloor.MaxAttachmentBytesPerSession";
        }
    }

    public static class Ai
    {
        public const string Enabled = "Chat.Ai.Enabled";
        public const string UsageGuard = "Chat.Ai.UsageGuard";
        public const string RequireOperatorForAnonymousHandoff = "Chat.Ai.RequireOperatorForAnonymousHandoff";
        public const string MaxRepliesPerSession = "Chat.Ai.MaxRepliesPerSession";
        public const string MaxTokensPerSession = "Chat.Ai.MaxTokensPerSession";
        public const string MaxTokensPerTenantPerDay = "Chat.Ai.MaxTokensPerTenantPerDay";
        public const string MaxAnonymousAiSessionsPerHour = "Chat.Ai.MaxAnonymousAiSessionsPerHour";
        public const string MaxSuggestionsPerOperatorPerDay = "Chat.Ai.MaxSuggestionsPerOperatorPerDay";
        public const string MaxSummariesPerOperatorPerDay = "Chat.Ai.MaxSummariesPerOperatorPerDay";
        public const string MaxHooshvareMessagesPerArticlePerDay = "Chat.Ai.MaxHooshvareMessagesPerArticlePerDay";
        public const string MaxRagChunksPerRequest = "Chat.Ai.MaxRagChunksPerRequest";
        public const string DoNotTrain = "Chat.Ai.DoNotTrain";
        public const string FallbackMessageKey = "Chat.Ai.FallbackMessageKey";
        public const string InboxAssistantKeys = "Chat.Ai.InboxAssistantKeys";
        public const string InboxAssistantAccessRules = "Chat.Ai.InboxAssistantAccessRules";
        /// <summary>Optional total cap in seconds for one AI assistant reply. 0 means no total cap.</summary>
        public const string TurnTimeoutSeconds = "Chat.Ai.TurnTimeoutSeconds";
        /// <summary>Seconds the messenger waits for any assistant reply before showing the unavailable state. Default 45.</summary>
        public const string ResponseWaitSeconds = "Chat.Ai.ResponseWaitSeconds";
    }

    public static class Realtime
    {
        public const string TypingIndicatorTtlSeconds = "Chat.Realtime.TypingIndicatorTtlSeconds";
        public const string PresenceTtlSeconds = "Chat.Realtime.PresenceTtlSeconds";
    }
}
