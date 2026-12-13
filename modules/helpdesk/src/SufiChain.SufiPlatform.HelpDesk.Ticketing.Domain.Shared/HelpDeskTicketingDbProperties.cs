namespace SufiChain.SufiPlatform.HelpDesk.Ticketing;

public static class HelpDeskTicketingDbProperties
{
    public const string ConnectionStringName = "SufiHelpDeskTicketing";

    public static string DbTablePrefix { get; set; } = "SufiHelpDesk.Ticketing.";

    public static string? DbSchema { get; set; }
}
