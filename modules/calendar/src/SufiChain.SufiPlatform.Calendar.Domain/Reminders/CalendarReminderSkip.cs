using SufiChain.SufiPlatform.Calendar.Events;

namespace SufiChain.SufiPlatform.Calendar.Reminders;

/// <summary>
/// Reads the skip marker stored on the reminder row.
/// </summary>
public static class CalendarReminderSkip
{
    public static bool IsRecorded(CalendarEvent calendarEvent, Guid reminderId)
    {
        var reminder = calendarEvent.Reminders.FirstOrDefault(item => item.Id == reminderId);
        return reminder?.SkipReason != null;
    }

    public static bool IsRecorded(EventReminder reminder) => reminder.SkipReason != null;
}
