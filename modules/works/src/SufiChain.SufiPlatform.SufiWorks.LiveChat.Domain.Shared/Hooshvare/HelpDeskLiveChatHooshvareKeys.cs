using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Hooshvare;

public static class HelpDeskVisitorSupportHooshvareKeys
{
    public const string Key = PlatformHooshvareKeys.HelpDeskVisitorSupport;

    public const string LocalizationResourceName = PlatformHooshvareKeys.LocalizationResources.LiveChat;

    public const int EntityVersion = 2;

    /// <summary>
    /// AGT-08: anonymous visitor turns may only call these CRM onboarding tools.
    /// </summary>
    public static readonly string[] AnonymousMcpToolNames =
    [
        "contacts.send_onboarding_otp",
        "contacts.verify_onboarding_otp",
        "contacts.register_onboarded_user",
        "contacts.complete_onboarding"
    ];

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
