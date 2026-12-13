namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.IssueTypes;

/// <summary>
/// Hierarchy rank. A child must sit exactly one rank under its parent: Epic, then Story, then Subtask.
/// </summary>
public enum TicketIssueTypeLevel
{
    Epic = 0,
    Story = 1,
    Subtask = 2
}
