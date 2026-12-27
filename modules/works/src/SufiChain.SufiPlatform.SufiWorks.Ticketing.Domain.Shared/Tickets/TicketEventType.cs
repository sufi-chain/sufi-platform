namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

/// <summary>
/// Categories of events recorded on the append-only <c>TicketEvent</c> timeline.
/// </summary>
public enum TicketEventType
{
    Created = 0,
    PriorityChanged = 1,
    Routed = 2,
    Assigned = 3,
    Reassigned = 4,
    Replied = 5,
    NoteAdded = 6,
    StatusChanged = 7,
    SlaAtRisk = 8,
    SlaBreached = 9,
    Escalated = 10,
    ReferredToOu = 11,
    Resolved = 12,
    Closed = 13,
    Reopened = 14,
    Cancelled = 15,
    KbDraftCreated = 16,
    InvoicePaid = 17,
    InvoiceRefunded = 18,
    IssueLinked = 19,
    IssueUnlinked = 20
}
