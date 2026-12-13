using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Links;

public static class TicketIssueLinkAccess
{
    public static void EnsureBoth(HelpDeskProjectAccessScope scope, Guid? sourceProjectId, Guid? targetProjectId)
    {
        scope.Ensure(sourceProjectId);
        scope.Ensure(targetProjectId);
    }

    public static List<Ticket> VisibleCandidates(
        IEnumerable<Ticket> tickets,
        HelpDeskProjectAccessScope scope,
        Guid exceptTicketId)
    {
        var list = new List<Ticket>();
        foreach (var ticket in tickets)
        {
            if (ticket.Id == exceptTicketId || !scope.Allows(ticket.ProjectId))
            {
                continue;
            }

            list.Add(ticket);
        }

        return list;
    }
}
