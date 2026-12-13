namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Permissions;

public static class ChatBotPermissions
{
    public const string GroupName = "ChatBot";

    public static class Bots
    {
        public const string Default = GroupName + ".Bots";
        public const string Manage = Default + ".Manage";
    }

    public static class Sessions
    {
        public const string View = GroupName + ".Sessions.View";
        public const string Handoff = GroupName + ".Sessions.Handoff";
    }

    public static class Bindings
    {
        public const string Manage = GroupName + ".Bindings.Manage";
    }
}
