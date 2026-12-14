namespace SufiChain.SufiPlatform.SufiCom.Chat.Features;

public static class ChatFeatures
{
    public const string GroupName = "Chat";
    public const string Enable = GroupName + ".Enable";
    public const string PublicWidget = GroupName + ".PublicWidget";
    public const string Attachments = GroupName + ".Attachments";
    public const string Realtime = GroupName + ".Realtime";

    public static class Usage
    {
        public const string MaxConcurrentOpenSessions = GroupName + ".Usage.MaxConcurrentOpenSessions";
        public const string MaxMessagesPerTenantPerDay = GroupName + ".Usage.MaxMessagesPerTenantPerDay";
    }

    public static class AiLimits
    {
        public const string MaxTokensPerTenantPerDay = GroupName + ".Ai.MaxTokensPerTenantPerDay";
        public const string MaxRepliesPerSession = GroupName + ".Ai.MaxRepliesPerSession";
    }

    public static class Retention
    {
        public const string MessageRetentionDays = GroupName + ".Retention.MessageRetentionDays";
        public const string ClosedSessionRetentionDays = GroupName + ".Retention.ClosedSessionRetentionDays";
        public const string UsageRecordRetentionDays = GroupName + ".Retention.UsageRecordRetentionDays";
    }

    public static class Ai
    {
        public const string Enable = GroupName + ".Ai.Enable";
        public const string UsageGuard = GroupName + ".Ai.UsageGuard";
        public const string AnonymousHandoff = GroupName + ".Ai.AnonymousHandoff";
    }
}
