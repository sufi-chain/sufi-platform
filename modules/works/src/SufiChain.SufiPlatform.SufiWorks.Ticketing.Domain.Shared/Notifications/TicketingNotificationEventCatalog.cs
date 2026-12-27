using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Notifications;

/// <summary>
/// Fixed set of ticket events exposed in the notification preference matrix UI
/// and resolved by the notification preference provider.
/// </summary>
public static class TicketingNotificationEventCatalog
{
    public const string Automation = "Automation";
    public const string Mentioned = "Mentioned";

    public static readonly IReadOnlyList<string> All = new[]
    {
        nameof(TicketEventType.Created),
        nameof(TicketEventType.Assigned),
        nameof(TicketEventType.Replied),
        nameof(TicketEventType.NoteAdded),
        nameof(TicketEventType.StatusChanged),
        nameof(TicketEventType.SlaAtRisk),
        nameof(TicketEventType.SlaBreached),
        nameof(TicketEventType.Escalated),
        nameof(TicketEventType.Resolved),
        nameof(TicketEventType.Closed),
        Automation,
        Mentioned
    };

    public static bool IsKnown(string eventName)
    {
        return All.Contains(eventName, StringComparer.Ordinal);
    }
}
