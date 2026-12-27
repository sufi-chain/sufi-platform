namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

/// <summary>
/// SLA computation state for a ticket, derived by the SLA scanner worker.
/// </summary>
public enum TicketSlaStatus
{
    OnTrack = 0,
    AtRisk = 1,
    Breached = 2,
    Paused = 3
}
