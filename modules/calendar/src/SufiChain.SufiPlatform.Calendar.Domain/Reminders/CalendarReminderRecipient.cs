using SufiChain.SufiPlatform.Calendar.Events;

namespace SufiChain.SufiPlatform.Calendar.Reminders;

/// <summary>
/// Picks who receives an in-app reminder. The event creator is used when the
/// reminder has no attendee with a user id (the editor can add a reminder
/// without adding attendees).
/// </summary>
public static class CalendarReminderRecipient
{
    public static Guid? ResolveUserId(CalendarEvent calendarEvent, EventAttendee? attendee)
    {
        if (attendee?.UserId is Guid attendeeUserId && attendeeUserId != Guid.Empty)
        {
            return attendeeUserId;
        }

        if (calendarEvent.CreatorId is Guid creatorId && creatorId != Guid.Empty)
        {
            return creatorId;
        }

        return null;
    }
}
