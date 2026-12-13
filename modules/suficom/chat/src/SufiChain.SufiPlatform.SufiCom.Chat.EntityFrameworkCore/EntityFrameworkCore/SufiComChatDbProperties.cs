namespace SufiChain.SufiPlatform.SufiCom.Chat.EntityFrameworkCore;

public static class SufiComChatDbProperties
{
    public static string DbTablePrefix { get; set; } = "SufiCom.Chat.";
    public static string? DbSchema { get; set; } = null;
    public const string ConnectionStringName = "SufiComChat";
}
