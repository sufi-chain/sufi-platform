namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

/// <summary>
/// Where a board move inserts the card inside the destination column.
/// </summary>
public enum TicketBoardRankPlace
{
    /// <summary>Insert before <c>BeforeTicketId</c>. A missing anchor appends.</summary>
    Before = 0,

    /// <summary>After the last ranked card in the column.</summary>
    End = 1,

    /// <summary>Before the first ranked card in the column.</summary>
    Start = 2
}
