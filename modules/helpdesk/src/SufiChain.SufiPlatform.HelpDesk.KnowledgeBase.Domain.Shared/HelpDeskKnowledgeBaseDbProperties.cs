namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;

public static class HelpDeskKnowledgeBaseDbProperties
{
    public const string ConnectionStringName = "SufiHelpDeskKnowledgeBase";

    public static string DbTablePrefix { get; set; } = "SufiHelpDesk.KB.";

    public static string? DbSchema { get; set; }
}
