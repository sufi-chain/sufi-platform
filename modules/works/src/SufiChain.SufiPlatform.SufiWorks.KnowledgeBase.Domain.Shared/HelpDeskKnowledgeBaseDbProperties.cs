namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;

public static class HelpDeskKnowledgeBaseDbProperties
{
    public const string ConnectionStringName = "SufiWorksKnowledgeBase";

    public static string DbTablePrefix { get; set; } = "SufiWorks.KB.";

    public static string? DbSchema { get; set; }
}
