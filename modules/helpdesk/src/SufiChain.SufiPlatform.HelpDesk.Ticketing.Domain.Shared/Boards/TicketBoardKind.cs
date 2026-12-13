namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

/// <summary>
/// Kanban boards list every ticket in the columns. Scrum boards open on the active sprint.
/// </summary>
public enum TicketBoardKind
{
    Kanban = 0,
    Scrum = 1
}
