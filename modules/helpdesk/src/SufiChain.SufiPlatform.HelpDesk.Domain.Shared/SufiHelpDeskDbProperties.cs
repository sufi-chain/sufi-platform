namespace SufiChain.SufiPlatform.HelpDesk;

public static class SufiHelpDeskDbProperties
{
    public const string ConnectionStringName = "SufiHelpDesk";

    public static string DbTablePrefix { get; set; } = "SufiHelpDesk.";

    public static string? DbSchema { get; set; }
}
