using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Components.Board;

public readonly record struct TicketBoardDropTarget(TicketBoardRankPlace Place, Guid? BeforeTicketId);

public sealed record TicketBoardDragPayload(Guid TicketId, Guid StatusId);

/// <summary>
/// Maps a pointer or keyboard move onto the rank place the server stores.
/// </summary>
public static class TicketBoardDrop
{
    public const string ItemType = "helpdesk-ticket";

    public static TicketBoardDropTarget At(IReadOnlyList<Guid> ticketIds, int index)
    {
        if (ticketIds.Count == 0 || index >= ticketIds.Count)
        {
            return new TicketBoardDropTarget(TicketBoardRankPlace.End, null);
        }

        if (index < 0)
        {
            index = 0;
        }

        return new TicketBoardDropTarget(TicketBoardRankPlace.Before, ticketIds[index]);
    }

    public static TicketBoardDropTarget Nudge(IReadOnlyList<Guid> ticketIds, int index, int direction)
    {
        if (direction < 0)
        {
            return new TicketBoardDropTarget(TicketBoardRankPlace.Before, ticketIds[index - 1]);
        }

        if (index >= ticketIds.Count - 2)
        {
            return new TicketBoardDropTarget(TicketBoardRankPlace.End, null);
        }

        return new TicketBoardDropTarget(TicketBoardRankPlace.Before, ticketIds[index + 2]);
    }
}
