namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.IssueTypes;

public static class TicketIssueTypeKeys
{
    public const string Task = "task";
    public const string Bug = "bug";
    public const string Story = "story";
    public const string Epic = "epic";

    public static bool IsSeed(string? key) => key is Task or Bug or Story or Epic;

    public static string CanonicalName(string key) => key switch
    {
        Task => "Task",
        Bug => "Bug",
        Story => "Story",
        Epic => "Epic",
        _ => key
    };
}
