using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Tickets;

/// <summary>
/// Status-menu rows for a ticket. Cancel is a real transition on the service-desk workflow.
/// </summary>
public static class TicketStatusMenu
{
    public static IEnumerable<TicketTransitionOptionDto> Moves(IEnumerable<TicketTransitionOptionDto>? transitions) =>
        transitions ?? [];
}
