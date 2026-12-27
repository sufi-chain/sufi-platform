using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Notifications;

/// <summary>
/// Hardcoded MVP channel defaults used when no DB row exists.
/// </summary>
public static class TicketingNotificationDefaultChannels
{
    public static TicketingNotificationChannels GetForEvent(string eventName)
    {
        var channels = TicketingNotificationChannels.InApp | TicketingNotificationChannels.Email;

        if (IsCritical(eventName))
        {
            channels |= TicketingNotificationChannels.Sms | TicketingNotificationChannels.Voice;
        }

        return channels;
    }

    public static bool IsCritical(string eventName)
    {
        return eventName == nameof(TicketEventType.SlaBreached)
            || eventName == nameof(TicketEventType.Escalated)
            || eventName == nameof(TicketEventType.SlaAtRisk);
    }
}
