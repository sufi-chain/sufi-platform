namespace SufiChain.SufiPlatform.HelpDesk.LiveChat;

public static class HelpDeskLiveChatDbProperties
{
    public const string ConnectionStringName = "SufiHelpDeskLiveChat";

    public static string DbTablePrefix { get; set; } = "SufiHelpDesk.LiveChat.";

    public static string? DbSchema { get; set; }
}
