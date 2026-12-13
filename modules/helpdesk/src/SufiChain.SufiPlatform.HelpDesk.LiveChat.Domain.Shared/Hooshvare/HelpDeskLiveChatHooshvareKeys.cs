using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Hooshvare;

public static class HelpDeskVisitorSupportHooshvareKeys
{
    public const string Key = PlatformHooshvareKeys.HelpDeskVisitorSupport;

    public const string LocalizationResourceName = PlatformHooshvareKeys.LocalizationResources.LiveChat;

    public const int EntityVersion = 1;

    public static readonly string[] ShortcutIds = ["Hello", "HowCanIHelp", "Escalate", "Goodbye"];

    public static class Context
    {
        public const string ProjectId = "projectId";
        public const string SessionId = "sessionId";
        public const string Conversation = "conversation";
    }
}

public static class HelpDeskOperatorAssistHooshvareKeys
{
    public const string Key = PlatformHooshvareKeys.HelpDeskOperatorAssist;
}
