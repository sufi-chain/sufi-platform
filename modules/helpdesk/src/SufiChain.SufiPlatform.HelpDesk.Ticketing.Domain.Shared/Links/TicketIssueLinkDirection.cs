namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Links;

/// <summary>
/// How the current ticket sees a stored source → target row.
/// Outward is the name on the source ticket. Inward is the name on the target ticket.
/// </summary>
public enum TicketIssueLinkDirection
{
    Outward = 0,
    Inward = 1
}
