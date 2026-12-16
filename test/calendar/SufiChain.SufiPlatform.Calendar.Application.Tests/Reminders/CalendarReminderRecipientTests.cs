using Shouldly;
using SufiChain.SufiPlatform.Calendar.Events;
using SufiChain.SufiPlatform.Calendar.Reminders;
using Xunit;

namespace SufiChain.SufiPlatform.Calendar.Reminders;

public class CalendarReminderRecipientTests
{
    [Fact]
    public void Prefers_attendee_user_over_creator()
    {
        var creator = Guid.NewGuid();
        var attendeeUser = Guid.NewGuid();
        var calendarEvent = Event(creator);
        var attendee = new EventAttendee(Guid.NewGuid(), calendarEvent.Id, attendeeUser, "ada@example.com", "Ada", AttendeeRole.Organizer);

        CalendarReminderRecipient.ResolveUserId(calendarEvent, attendee).ShouldBe(attendeeUser);
    }

    [Fact]
    public void Falls_back_to_creator_when_there_is_no_attendee_user()
    {
        var creator = Guid.NewGuid();
        var calendarEvent = Event(creator);

        CalendarReminderRecipient.ResolveUserId(calendarEvent, null).ShouldBe(creator);
    }

    [Fact]
    public void Returns_null_when_nobody_can_be_notified()
    {
        var calendarEvent = Event(null);
        CalendarReminderRecipient.ResolveUserId(calendarEvent, null).ShouldBeNull();
    }

    private static CalendarEvent Event(Guid? creatorId)
    {
        var start = new DateTime(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);
        var calendarEvent = new CalendarEvent(Guid.NewGuid(), null, Guid.NewGuid(), "Planning", start, start.AddHours(1), false, "UTC");
        calendarEvent.CreatorId = creatorId;
        return calendarEvent;
    }
}
