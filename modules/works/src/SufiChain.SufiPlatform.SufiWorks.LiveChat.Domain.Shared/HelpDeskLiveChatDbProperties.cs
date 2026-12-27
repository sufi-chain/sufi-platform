namespace SufiChain.SufiPlatform.SufiWorks.LiveChat;

public static class HelpDeskLiveChatDbProperties
{
    public const string ConnectionStringName = "SufiWorksLiveChat";

    public static string DbTablePrefix { get; set; } = "SufiWorks.LiveChat.";

    public static string? DbSchema { get; set; }
}
