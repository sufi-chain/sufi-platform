namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Features;

public static class ChatBotFeatures
{
    public const string GroupName = "ChatBot";

    /// <summary>
    /// Per-tenant enable switch. This is a feature flag, not a paid plan.
    /// </summary>
    public const string Enable = GroupName + ".Enable";

    /// <summary>
    /// Per-tenant switch for model replies after intake. This is a feature flag, not a paid plan.
    /// A host without the completion source still serves intake.
    /// </summary>
    public const string AiReplies = GroupName + ".AiReplies";
}
