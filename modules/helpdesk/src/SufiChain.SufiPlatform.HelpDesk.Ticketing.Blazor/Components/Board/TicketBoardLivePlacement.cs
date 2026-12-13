using SufiChain.SufiPlatform.HelpDesk.Ticketing.Realtime;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Components.Board;

public interface ITicketBoardLiveColumn
{
    Guid StatusId { get; }

    long TotalCount { get; set; }

    /// <summary>Number of loaded cards. The next page starts after this prefix.</summary>
    int ServerSkip { get; set; }

    List<TicketListDto> Tickets { get; }
}

public enum TicketBoardLiveVisibility
{
    Show = 0,
    HideLoadedOnly = 1,
    HideAndDropUnloaded = 2
}

/// <summary>
/// In-memory board column updates for one realtime ticket change.
/// Rank order matches an ascending board-rank query: null ranks come first.
/// </summary>
public static class TicketBoardLivePlacement
{
    public static bool BelongsToProject(Guid? ticketProjectId, Guid boardProjectId)
    {
        if (boardProjectId == Guid.Empty)
        {
            return ticketProjectId is null || ticketProjectId == Guid.Empty;
        }

        return ticketProjectId == boardProjectId;
    }

    /// <summary>True when this board still has the ticket or just lost it to another project.</summary>
    public static bool AddressesProject(TicketingRealtimeEventDto change, Guid boardProjectId) =>
        BelongsToProject(change.ProjectId, boardProjectId)
        || (change.LeftProject && BelongsToProject(change.PreviousProjectId, boardProjectId));

    public static bool MatchesKeyword(string? number, string? subject, string? keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return true;
        }

        var term = keyword.Trim();
        return Contains(number, term) || Contains(subject, term);
    }

    public static TicketBoardLiveVisibility Visibility(
        TicketingRealtimeKind kind,
        bool fetched,
        bool projectMatches,
        bool keywordMatches,
        bool keywordActive,
        bool leftThisProject = false)
    {
        if (leftThisProject && !projectMatches)
        {
            return TicketBoardLiveVisibility.HideAndDropUnloaded;
        }

        if (kind == TicketingRealtimeKind.Deleted || !fetched)
        {
            return keywordActive
                ? TicketBoardLiveVisibility.HideLoadedOnly
                : TicketBoardLiveVisibility.HideAndDropUnloaded;
        }

        if (!projectMatches)
        {
            return TicketBoardLiveVisibility.HideAndDropUnloaded;
        }

        if (!keywordMatches)
        {
            return TicketBoardLiveVisibility.HideLoadedOnly;
        }

        return TicketBoardLiveVisibility.Show;
    }

    /// <summary>
    /// Moves, inserts, or removes one card. Returns true when the card is on a loaded column.
    /// </summary>
    public static bool Apply(
        IEnumerable<ITicketBoardLiveColumn> columns,
        Guid ticketId,
        TicketListDto? ticket,
        Guid? previousStatusId,
        bool dropUnloaded,
        bool isNew)
    {
        var list = columns.ToList();
        var loaded = list.FirstOrDefault(column => column.Tickets.Exists(item => item.Id == ticketId));
        var destination = ticket == null
            ? null
            : list.FirstOrDefault(column => column.StatusId == ticket.WorkflowStatusId);

        if (ticket == null || destination == null)
        {
            if (loaded != null)
            {
                Remove(loaded, ticketId);
                return false;
            }

            if (dropUnloaded)
            {
                DropUnloaded(list, previousStatusId);
            }

            return false;
        }

        var fullyLoaded = destination.Tickets.Count >= destination.TotalCount;
        var openedEmpty = destination.Tickets.Count == 0 && destination.TotalCount == 0;
        var removedFromDestination = loaded == destination;

        if (loaded != null && loaded != destination)
        {
            Remove(loaded, ticketId);
            destination.TotalCount++;
        }
        else if (loaded == null && previousStatusId is Guid previous && previous != destination.StatusId)
        {
            DropUnloaded(list, previous);
            destination.TotalCount++;
        }
        else if (loaded == null && isNew)
        {
            destination.TotalCount++;
        }

        if (removedFromDestination)
        {
            destination.Tickets.RemoveAll(item => item.Id == ticketId);
        }

        if (!Fits(destination, ticket.BoardRank, fullyLoaded, openedEmpty, removedFromDestination))
        {
            return false;
        }

        Insert(destination, ticket);
        return true;
    }

    public static int CompareRank(string? left, string? right)
    {
        var leftEmpty = string.IsNullOrEmpty(left);
        var rightEmpty = string.IsNullOrEmpty(right);
        if (leftEmpty && rightEmpty)
        {
            return 0;
        }

        if (leftEmpty)
        {
            return -1;
        }

        if (rightEmpty)
        {
            return 1;
        }

        return string.CompareOrdinal(left, right);
    }

    private static bool Fits(
        ITicketBoardLiveColumn column,
        string? rank,
        bool fullyLoaded,
        bool openedEmpty,
        bool removedFromDestination)
    {
        if (fullyLoaded || openedEmpty || (removedFromDestination && column.Tickets.Count == 0))
        {
            return true;
        }

        if (column.Tickets.Count == 0)
        {
            return false;
        }

        return CompareRank(rank, column.Tickets[^1].BoardRank) <= 0;
    }

    private static void Insert(ITicketBoardLiveColumn column, TicketListDto ticket)
    {
        var index = 0;
        while (index < column.Tickets.Count && CompareRank(column.Tickets[index].BoardRank, ticket.BoardRank) <= 0)
        {
            index++;
        }

        column.Tickets.Insert(index, ticket);
    }

    private static void Remove(ITicketBoardLiveColumn column, Guid ticketId)
    {
        if (column.Tickets.RemoveAll(item => item.Id == ticketId) > 0 && column.TotalCount > 0)
        {
            column.TotalCount--;
        }
    }

    private static void DropUnloaded(IReadOnlyList<ITicketBoardLiveColumn> columns, Guid? statusId)
    {
        if (statusId is not Guid id)
        {
            return;
        }

        var column = columns.FirstOrDefault(item => item.StatusId == id);
        if (column == null || column.TotalCount <= column.Tickets.Count || column.TotalCount <= 0)
        {
            return;
        }

        column.TotalCount--;
    }

    private static bool Contains(string? value, string term) =>
        !string.IsNullOrEmpty(value) && value.Contains(term, StringComparison.OrdinalIgnoreCase);
}
