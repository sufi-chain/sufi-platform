namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

/// <summary>
/// Ticket priority. Ordered ascending: Low is the least urgent, Critical the most.
/// </summary>
public enum TicketPriority
{
    Low = 0,
    Normal = 1,
    High = 2,
    Urgent = 3,
    Critical = 4
}
