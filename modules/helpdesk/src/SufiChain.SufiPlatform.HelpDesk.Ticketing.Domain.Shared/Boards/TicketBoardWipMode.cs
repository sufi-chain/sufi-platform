namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

/// <summary>
/// What a column does when a move would pass its work-in-progress limit.
/// Existing columns and missing values stay on <see cref="Warn"/>.
/// </summary>
public enum TicketBoardWipMode
{
    Warn = 0,
    Block = 1
}
