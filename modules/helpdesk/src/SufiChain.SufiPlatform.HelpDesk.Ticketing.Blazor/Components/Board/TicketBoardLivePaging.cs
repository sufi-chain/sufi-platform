using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Components.Board;

/// <summary>
/// The loaded cards are a rank prefix of the column. The next page starts at that count,
/// so a card that jumps into or out of the window cannot shift the following page.
/// </summary>
public static class TicketBoardLivePaging
{
    public static void RememberPrefix(ITicketBoardLiveColumn column) =>
        column.ServerSkip = column.Tickets.Count;

    /// <summary>
    /// Appends a page after the loaded prefix. Cards already on the board are refreshed in place
    /// and do not advance the skip past the next unseen card.
    /// </summary>
    public static int AppendPage(ITicketBoardLiveColumn column, IReadOnlyList<TicketListDto> page)
    {
        var added = 0;
        foreach (var item in page)
        {
            var index = column.Tickets.FindIndex(ticket => ticket.Id == item.Id);
            if (index >= 0)
            {
                if (string.IsNullOrWhiteSpace(item.AssignedAgentName))
                {
                    item.AssignedAgentName = column.Tickets[index].AssignedAgentName;
                }

                item.BoardRank ??= column.Tickets[index].BoardRank;
                column.Tickets[index] = item;
                continue;
            }

            column.Tickets.Add(item);
            added++;
        }

        column.ServerSkip = column.Tickets.Count;
        return added;
    }
}
