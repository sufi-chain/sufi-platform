namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

/// <summary>
/// An agent may be assigned until the status is final or cancelled.
/// </summary>
public static class TicketAssignment
{
    public static bool CanChangeAssignee(bool isFinal, bool isCancelled) => !isFinal && !isCancelled;
}
