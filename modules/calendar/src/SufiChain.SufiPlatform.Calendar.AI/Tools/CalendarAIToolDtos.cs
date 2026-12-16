using SufiChain.SufiPlatform.Calendar.Events;

namespace SufiChain.SufiPlatform.Calendar.AI.Tools;

public class CalendarAIFreeBusyInput
{
    public List<Guid> CalendarIds { get; set; } = new();

    public DateTime FromUtc { get; set; }

    public DateTime ToUtc { get; set; }
}

public class CalendarAIFindFreeSlotsInput : CalendarAIFreeBusyInput
{
    public TimeSpan Duration { get; set; }
}

public class CalendarAICreateEventInput
{
    public Guid CalendarId { get; set; }

    public string Title { get; set; } = string.Empty;

    public DateTime StartUtc { get; set; }

    public DateTime EndUtc { get; set; }

    public bool IsAllDay { get; set; }

    public string TimeZoneId { get; set; } = "UTC";

    public string? Location { get; set; }

    public string? Description { get; set; }

    public Guid? AvailabilityCalendarId { get; set; }

    public string? SourceType { get; set; }

    public string? SourceId { get; set; }

    public bool Confirmed { get; set; }
}

public class CalendarAISearchEventsInput
{
    public Guid? CalendarId { get; set; }

    public DateTime? FromUtc { get; set; }

    public DateTime? ToUtc { get; set; }

    public string? TitleContains { get; set; }

    public int MaxResultCount { get; set; } = 10;
}

public class CalendarAIMoveEventInput
{
    public Guid EventId { get; set; }

    public DateTime MovedStartUtc { get; set; }

    public DateTime MovedEndUtc { get; set; }

    public bool Confirmed { get; set; }
}

public class CalendarAICancelEventInput
{
    public Guid EventId { get; set; }

    public bool Confirmed { get; set; }
}

public class CalendarAIMoveOccurrenceInput
{
    public Guid EventId { get; set; }

    public DateTime OriginalStartUtc { get; set; }

    public DateTime MovedStartUtc { get; set; }

    public DateTime MovedEndUtc { get; set; }

    public bool ThisAndFollowing { get; set; }

    public bool Confirmed { get; set; }
}

public class CalendarAICancelOccurrenceInput
{
    public Guid EventId { get; set; }

    public DateTime OriginalStartUtc { get; set; }

    public bool ThisAndFollowing { get; set; }

    public bool Confirmed { get; set; }
}

public class CalendarAITestAvailabilityInput
{
    public Guid CalendarId { get; set; }

    public DateTime UtcInstant { get; set; }
}

public class CalendarAIListCalendarsInput
{
    public string? Filter { get; set; }
}

public class CalendarAIGetWorkingHoursInput
{
    public Guid CalendarId { get; set; }
}

public class CalendarAIGetCurrentTimeInput
{
    public Guid? CalendarId { get; set; }

    public string? TimeZoneId { get; set; }
}

public class CalendarAIEventResult
{
    public Guid Id { get; set; }

    public Guid CalendarId { get; set; }

    public string Title { get; set; } = string.Empty;

    public DateTime StartUtc { get; set; }

    public DateTime EndUtc { get; set; }

    public string Status { get; set; } = string.Empty;

    public string? Location { get; set; }

    public bool RequiresConfirmation { get; set; }

    public string? ConfirmationSummary { get; set; }

    public bool Written { get; set; }

    public DateTime? ProposedStartUtc { get; set; }

    public DateTime? ProposedEndUtc { get; set; }

    public string? Message { get; set; }

    public const string WaitingForConfirmMessage =
        "Nothing was written. Ask the user to confirm. Do not say the calendar was changed.";

    public static CalendarAIEventResult Preview(
        Guid id,
        Guid calendarId,
        string title,
        DateTime currentStartUtc,
        DateTime currentEndUtc,
        DateTime proposedStartUtc,
        DateTime proposedEndUtc,
        string summary)
    {
        return new CalendarAIEventResult
        {
            Id = id,
            CalendarId = calendarId,
            Title = title,
            StartUtc = currentStartUtc,
            EndUtc = currentEndUtc,
            ProposedStartUtc = proposedStartUtc,
            ProposedEndUtc = proposedEndUtc,
            RequiresConfirmation = true,
            Written = false,
            ConfirmationSummary = summary,
            Message = WaitingForConfirmMessage
        };
    }

    public static CalendarAIEventResult From(CalendarEventDto dto)
    {
        return new CalendarAIEventResult
        {
            Id = dto.Id,
            CalendarId = dto.CalendarId,
            Title = dto.Title,
            StartUtc = dto.StartUtc,
            EndUtc = dto.EndUtc,
            Status = dto.Status.ToString(),
            Location = dto.Location,
            Written = true
        };
    }
}
