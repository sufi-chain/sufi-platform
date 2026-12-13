using SufiChain.SufiBlazor.Components;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor;

public static class TicketWorkflowStatusLook
{
    public static SbColor Color(TicketDto ticket) => Color(ticket.IsCancelled, ticket.IsFinal, ticket.PausesSla, ticket.StopsSla);

    public static SbColor Color(TicketListDto ticket) => Color(ticket.IsCancelled, ticket.IsFinal, ticket.PausesSla, ticket.StopsSla);

    public static SbColor Color(bool isCancelled, bool isFinal, bool pausesSla, bool stopsSla)
    {
        if (isCancelled)
        {
            return SbColor.Danger;
        }

        if (isFinal)
        {
            return SbColor.Muted;
        }

        if (pausesSla)
        {
            return SbColor.Warning;
        }

        if (stopsSla)
        {
            return SbColor.Success;
        }

        return SbColor.Primary;
    }
}
