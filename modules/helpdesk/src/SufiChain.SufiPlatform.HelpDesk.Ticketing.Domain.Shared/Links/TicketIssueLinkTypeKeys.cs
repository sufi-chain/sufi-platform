namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Links;

/// <summary>
/// Built-in Jira-style link types. Tenants can add more; these keys stay stable.
/// </summary>
public static class TicketIssueLinkTypeKeys
{
    public const string Duplicates = "duplicates";

    public const string Relates = "relates";

    public const string Blocks = "blocks";
}
