using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Hooshvare;

public static class ChatHooshvareKeys
{
    public const string LocalizationResourceName = PlatformHooshvareKeys.LocalizationResources.Chat;

    public const int EntityVersion = 1;

    /// <summary>
    /// Home agent answers from its own session, so it does not require a live conversation.
    /// </summary>
    public const int HomeAgentEntityVersion = 2;

    public static class OperatorReply
    {
        public const string Key = PlatformHooshvareKeys.ChatOperatorReply;

        public static readonly string[] ShortcutIds =
        [
            "Rewrite",
            "ImproveTone",
            "GenerateFromPrompt"
        ];
    }

    public static class PublicAssistant
    {
        public const string Key = PlatformHooshvareKeys.ChatPublicAssistant;

        public static readonly string[] ShortcutIds = [];
    }

    public static class HomeAgent
    {
        public const string Key = PlatformHooshvareKeys.ChatHomeAgent;

        public static readonly string[] ShortcutIds = [];
    }
}
