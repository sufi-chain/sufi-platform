using SufiChain.SufiPlatform.SufiWorks.Ticketing.Realtime;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Components.Board;

/// <summary>
/// Decides when a watching board must reload from the server instead of patching the cards it already has.
/// A saved query, a project departure, or a destination column this client has not loaded all take that path.
/// </summary>
public static class TicketBoardLiveSync
{
    public static bool NeedsServerReload(
        bool hasQueryOrFilter,
        IEnumerable<Guid> loadedStatusIds,
        TicketingRealtimeEventDto change)
    {
        if (hasQueryOrFilter || change.LeftProject)
        {
            return true;
        }

        if (change.Kind == TicketingRealtimeKind.Deleted || change.WorkflowStatusId == Guid.Empty)
        {
            return false;
        }

        foreach (var statusId in loadedStatusIds)
        {
            if (statusId == change.WorkflowStatusId)
            {
                return false;
            }
        }

        return true;
    }
}
