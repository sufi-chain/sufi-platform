namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

public enum TicketBoardWipDecision
{
    Allow = 0,
    Warn = 1,
    Block = 2
}

/// <summary>
/// Work-in-progress check for a card entering a column. Reordering inside the column does not change the count.
/// </summary>
public static class TicketBoardWip
{
    public static TicketBoardWipDecision Evaluate(int? limit, TicketBoardWipMode mode, long occupancy, bool enteringColumn)
    {
        if (!enteringColumn || limit is not int cap || occupancy < cap)
        {
            return TicketBoardWipDecision.Allow;
        }

        return mode == TicketBoardWipMode.Block
            ? TicketBoardWipDecision.Block
            : TicketBoardWipDecision.Warn;
    }
}
