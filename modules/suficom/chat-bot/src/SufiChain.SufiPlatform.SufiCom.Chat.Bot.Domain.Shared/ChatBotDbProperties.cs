namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot;

public static class ChatBotDbProperties
{
    public static string DbTablePrefix { get; set; } = "SufiCom.ChatBot.";

    public static string? DbSchema { get; set; }

    public const string ConnectionStringName = "ChatBot";
}
