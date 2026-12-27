namespace SufiChain.SufiPlatform.SufiWorks.Ticketing;

public static class HelpDeskTicketingDbProperties
{
    public const string ConnectionStringName = "SufiWorksTicketing";

    public static string DbTablePrefix { get; set; } = "SufiWorks.Ticketing.";

    public static string? DbSchema { get; set; }
}
