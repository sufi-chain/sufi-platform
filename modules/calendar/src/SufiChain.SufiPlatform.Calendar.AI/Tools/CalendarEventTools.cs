using SufiChain.SufiPlatform.SufiAI;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Calendar.Calendars;
using SufiChain.SufiPlatform.Calendar.Events;
using Volo.Abp.Data;

namespace SufiChain.SufiPlatform.Calendar.AI.Tools;

public class CalendarCreateEventTool : CalendarAIToolBase
{
    private readonly ICalendarEventAppService _calendarEventAppService;

    public CalendarCreateEventTool(ICalendarEventAppService calendarEventAppService)
    {
        _calendarEventAppService = calendarEventAppService;
    }

    public override string Name => CalendarAIToolNames.CreateEvent;

    public AgentActionEffect Effect => AgentActionEffect.Write;

    public override string Description => "Creates a calendar event after resolving only the data required for scheduling. Users may ask in Farsi; when they do, interpret Farsi relative-date words and report dates in the Jalali calendar unless the user asks otherwise. If calendarId is unknown, call calendar.list_calendars and use the default or first matching calendar when the user says personal/default/first calendar. If the user says default timezone, inherit the selected calendar TimeZoneId; do not ask a separate timezone question. Before interpreting relative dates, Persian calendar dates, or next working-day requests, call calendar.get_current_time. A title may be formed from the user's subject. If date, start, or end/duration is missing, ask one short natural question. Convert local times to UTC before calling. Report success only from the returned event id/times.";

    public override string ParameterSchema => CalendarAIToolSchemas.CreateEvent;

    public override async Task<SufiAIToolExecutionResult> ExecuteAsync(
        SufiAIToolExecutionContext context,
        Dictionary<string, object?> parameters,
        CancellationToken cancellationToken = default)
    {
        var input = ReadInput<CalendarAICreateEventInput>(parameters);
        return await SuccessAsync(await CreateEventAsync(
            input.CalendarId,
            input.Title,
            input.StartUtc,
            input.EndUtc,
            input.IsAllDay,
            input.TimeZoneId,
            input.Location,
            input.Description,
            input.AvailabilityCalendarId,
            input.SourceType,
            input.SourceId,
            input.Confirmed,
            cancellationToken));
    }

    [SufiAiMcpTool(CalendarAIToolNames.CreateEvent, "Call this in the same turn they ask to put an event on the calendar. A repeating reminder on this agent is agent.save_routine. Creates a calendar event after resolving only the data required for scheduling. Users may ask in Farsi; when they do, interpret Farsi relative-date words and report dates in the Jalali calendar unless the user asks otherwise. If calendarId is unknown, call calendar.list_calendars and use the default or first matching calendar when the user says personal/default/first calendar. If the user says default timezone, inherit the selected calendar TimeZoneId; do not ask a separate timezone question. Before interpreting relative dates, Persian calendar dates, or next working-day requests, call calendar.get_current_time. A title may be formed from the user's subject. If date, start, or end/duration is missing, ask one short natural question. Convert local times to UTC before calling. Report success only from the returned event id/times.", Effect = AgentActionEffect.Write)]
    public virtual async Task<CalendarAIEventResult> CreateEventAsync(
        Guid calendarId,
        string title,
        DateTime startUtc,
        DateTime endUtc,
        bool isAllDay = false,
        string timeZoneId = "UTC",
        string? location = null,
        string? description = null,
        Guid? availabilityCalendarId = null,
        string? sourceType = null,
        string? sourceId = null,
        bool confirmed = false,
        CancellationToken cancellationToken = default)
    {
        if (!confirmed)
        {
            return CalendarAIEventResult.Preview(Guid.Empty, calendarId, title, startUtc, endUtc, startUtc, endUtc, "create");
        }

        var result = await _calendarEventAppService.CreateAsync(new CreateUpdateCalendarEventDto
        {
            CalendarId = calendarId,
            Title = title,
            StartUtc = startUtc,
            EndUtc = endUtc,
            IsAllDay = isAllDay,
            TimeZoneId = timeZoneId,
            Location = location,
            Description = description,
            AvailabilityCalendarId = availabilityCalendarId,
            SourceType = sourceType,
            SourceId = sourceId
        });

        return CalendarAIEventResult.From(result);
    }
}

public class CalendarSearchEventsTool : CalendarAIToolBase
{
    private readonly ICalendarEventAppService _calendarEventAppService;
    private readonly ICalendarCatalogIntegrationService _calendarCatalog;
    private readonly ILogger<CalendarSearchEventsTool> _logger;

    public CalendarSearchEventsTool(
        ICalendarEventAppService calendarEventAppService,
        ICalendarCatalogIntegrationService calendarCatalog,
        ILogger<CalendarSearchEventsTool> logger)
    {
        _calendarEventAppService = calendarEventAppService;
        _calendarCatalog = calendarCatalog;
        _logger = logger;
    }

    public override string Name => CalendarAIToolNames.SearchEvents;

    public override string Description => "Searches events on every calendar the user can see: personal, inherited, and shared. Each result includes CalendarName, CalendarKind, VisibilityRelation (Own, Inherited, Shared), BlocksPersonalTime, and AvailabilityRole (PersonalBusy, WorkCommitment, PublicObservance). Default/holiday observances do not occupy personal time. Personal and Public (inherited or shared) calendars do. Omit calendarId for availability across all visible calendars. Call calendar.get_current_time before relative or Persian dates. Never invent an event id.";

    public override string ParameterSchema => CalendarAIToolSchemas.SearchEvents;

    public override async Task<SufiAIToolExecutionResult> ExecuteAsync(
        SufiAIToolExecutionContext context,
        Dictionary<string, object?> parameters,
        CancellationToken cancellationToken = default)
    {
        var input = ReadInput<CalendarAISearchEventsInput>(parameters);
        return await SuccessAsync(await SearchEventsAsync(
            input.CalendarId,
            input.FromUtc,
            input.ToUtc,
            input.TitleContains,
            input.MaxResultCount,
            cancellationToken));
    }

    [SufiAiMcpTool(CalendarAIToolNames.SearchEvents, "Searches events on every calendar the user can see: personal, inherited, and shared. Each result includes CalendarName, CalendarKind, VisibilityRelation (Own, Inherited, Shared), BlocksPersonalTime, and AvailabilityRole (PersonalBusy, WorkCommitment, PublicObservance). Default/holiday observances do not occupy personal time. Personal and Public (inherited or shared) calendars do. Omit calendarId for availability across all visible calendars. Call calendar.get_current_time before relative or Persian dates. Never invent an event id.", ReadOnly = true)]
    public virtual async Task<object> SearchEventsAsync(
        Guid? calendarId = null,
        DateTime? fromUtc = null,
        DateTime? toUtc = null,
        string? titleContains = null,
        int maxResultCount = 10,
        CancellationToken cancellationToken = default)
    {
        var calendars = await _calendarCatalog.GetVisibleCalendarsAsync();
        var calendarsById = calendars.ToDictionary(calendar => calendar.Id);
        var inheritedCalendarIds = CollectInheritedCalendarIds(calendars, calendarId);

        var result = await _calendarEventAppService.GetListAsync(new GetEventListInput
        {
            FromUtc = fromUtc,
            ToUtc = toUtc,
            MaxResultCount = Math.Clamp(maxResultCount, 1, 50)
        });

        var events = result.Items.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(titleContains))
        {
            events = events.Where(calendarEvent =>
                calendarEvent.Title.Contains(titleContains, StringComparison.OrdinalIgnoreCase));
        }

        var live = events.Select(calendarEvent =>
        {
            calendarsById.TryGetValue(calendarEvent.CalendarId, out var source);
            var visibilityRelation = CalendarEventAvailabilitySemantics.GetVisibilityRelation(
                calendarEvent.CalendarId,
                calendarId,
                inheritedCalendarIds);
            var kind = source?.Kind
                       ?? InferKind(visibilityRelation);

            return new
            {
                calendarEvent.Id,
                calendarEvent.CalendarId,
                CalendarName = source?.Name,
                CalendarKind = kind.ToString(),
                calendarEvent.Title,
                calendarEvent.StartUtc,
                calendarEvent.EndUtc,
                calendarEvent.IsAllDay,
                calendarEvent.TimeZoneId,
                Status = calendarEvent.Status.ToString(),
                calendarEvent.Location,
                VisibilityRelation = visibilityRelation,
                IsInherited = visibilityRelation == CalendarEventAvailabilitySemantics.InheritedRelation,
                BlocksPersonalTime = CalendarEventAvailabilitySemantics.BlocksPersonalTime(kind),
                AvailabilityRole = CalendarEventAvailabilitySemantics.GetAvailabilityRole(kind)
            };
        }).ToList();

        _logger.LogInformation(
            "calendar.search_events post-filter live set count {Count}: {Events}",
            live.Count,
            string.Join(
                "; ",
                live.Select(item =>
                    $"{item.Id}|{item.Title}|{item.StartUtc:o}|{item.EndUtc:o}|{item.CalendarId}|{item.CalendarName}")));

        return live;
    }

    private static HashSet<Guid> CollectInheritedCalendarIds(
        IReadOnlyList<CalendarLookupDto> calendars,
        Guid? activeCalendarId)
    {
        var inheritedIds = new HashSet<Guid>();
        foreach (var calendar in calendars)
        {
            var include = !activeCalendarId.HasValue
                          || calendar.Id == activeCalendarId.Value
                          || calendar.Kind == CalendarKind.Personal;
            if (!include)
            {
                continue;
            }

            foreach (var inheritance in calendar.Inheritances)
            {
                inheritedIds.Add(inheritance.ParentCalendarId);
            }
        }

        return inheritedIds;
    }

    private static CalendarKind InferKind(string visibilityRelation)
    {
        return visibilityRelation == CalendarEventAvailabilitySemantics.OwnRelation
            ? CalendarKind.Personal
            : CalendarKind.Public;
    }
}

public class CalendarMoveEventTool : CalendarAIToolBase
{
    private readonly ICalendarEventAppService _calendarEventAppService;

    public CalendarMoveEventTool(ICalendarEventAppService calendarEventAppService)
    {
        _calendarEventAppService = calendarEventAppService;
    }

    public override string Name => CalendarAIToolNames.MoveEvent;

    public AgentActionEffect Effect => AgentActionEffect.Write;

    public override string Description => "Moves a normal non-recurring calendar event only when eventId is known from tool results, not guesses. Users may ask in Farsi; when they do, interpret Farsi relative-date words and report dates in the Jalali calendar unless the user asks otherwise. If the user identifies the event by title or conversation, first call calendar.search_events. Before interpreting relative dates or next working-day requests, call calendar.get_current_time. Preserve title, timezone, calendar, status, and other details; preserve the original duration unless the user asks otherwise. Convert requested local move time to UTC using the event or calendar timezone. Report success only from the returned event.";

    public override string ParameterSchema => CalendarAIToolSchemas.MoveEvent;

    public override async Task<SufiAIToolExecutionResult> ExecuteAsync(
        SufiAIToolExecutionContext context,
        Dictionary<string, object?> parameters,
        CancellationToken cancellationToken = default)
    {
        var input = ReadInput<CalendarAIMoveEventInput>(parameters);
        return await SuccessAsync(await MoveEventAsync(input.EventId, input.MovedStartUtc, input.MovedEndUtc, input.Confirmed, cancellationToken));
    }

    [SufiAiMcpTool(CalendarAIToolNames.MoveEvent, "Moves a normal non-recurring calendar event only when eventId is known from tool results, not guesses. Users may ask in Farsi; when they do, interpret Farsi relative-date words and report dates in the Jalali calendar unless the user asks otherwise. If the user identifies the event by title or conversation, first call calendar.search_events. Before interpreting relative dates or next working-day requests, call calendar.get_current_time. Preserve title, timezone, calendar, status, and other details; preserve the original duration unless the user asks otherwise. Convert requested local move time to UTC using the event or calendar timezone. Report success only from the returned event.", Effect = AgentActionEffect.Write)]
    public virtual async Task<CalendarAIEventResult> MoveEventAsync(
        Guid eventId,
        DateTime movedStartUtc,
        DateTime movedEndUtc,
        bool confirmed = false,
        CancellationToken cancellationToken = default)
    {
        var existing = await _calendarEventAppService.GetAsync(eventId);
        if (!confirmed)
        {
            return CalendarAIEventResult.Preview(
                existing.Id,
                existing.CalendarId,
                existing.Title,
                existing.StartUtc,
                existing.EndUtc,
                movedStartUtc,
                movedEndUtc,
                "move");
        }

        var result = await _calendarEventAppService.UpdateAsync(eventId, new CreateUpdateCalendarEventDto
        {
            CalendarId = existing.CalendarId,
            Title = existing.Title,
            StartUtc = movedStartUtc,
            EndUtc = movedEndUtc,
            IsAllDay = existing.IsAllDay,
            TimeZoneId = existing.TimeZoneId,
            Location = existing.Location,
            Description = existing.Description,
            Color = existing.Color,
            Status = existing.Status,
            AvailabilityCalendarId = existing.AvailabilityCalendarId,
            SourceType = existing.SourceType,
            SourceId = existing.SourceId,
            RecurrenceRule = existing.RecurrenceRule,
            ExtraProperties = existing.ExtraProperties
        });

        return CalendarAIEventResult.From(result);
    }
}

public class CalendarCancelEventTool : CalendarAIToolBase
{
    private readonly ICalendarEventAppService _calendarEventAppService;

    public CalendarCancelEventTool(ICalendarEventAppService calendarEventAppService)
    {
        _calendarEventAppService = calendarEventAppService;
    }

    public override string Name => CalendarAIToolNames.CancelEvent;

    public AgentActionEffect Effect => AgentActionEffect.Write;

    public override string Description => "Cancels a normal calendar event by setting its status to Cancelled only when eventId is known from tool results, not guesses. If the user identifies the event by title or conversation, first call calendar.search_events. If the user asks to reschedule, create or move the replacement only after this tool returns success. Report success only from returned tool data.";

    public override string ParameterSchema => CalendarAIToolSchemas.CancelEvent;

    public override async Task<SufiAIToolExecutionResult> ExecuteAsync(
        SufiAIToolExecutionContext context,
        Dictionary<string, object?> parameters,
        CancellationToken cancellationToken = default)
    {
        var input = ReadInput<CalendarAICancelEventInput>(parameters);
        return await SuccessAsync(await CancelEventAsync(input.EventId, input.Confirmed, cancellationToken));
    }

    [SufiAiMcpTool(CalendarAIToolNames.CancelEvent, "Cancels a normal calendar event by setting its status to Cancelled only when eventId is known from tool results, not guesses. If the user identifies the event by title or conversation, first call calendar.search_events. If the user asks to reschedule, create or move the replacement only after this tool returns success. Report success only from returned tool data.", Effect = AgentActionEffect.Write)]
    public virtual async Task<CalendarAIEventResult> CancelEventAsync(
        Guid eventId,
        bool confirmed = false,
        CancellationToken cancellationToken = default)
    {
        var existing = await _calendarEventAppService.GetAsync(eventId);
        if (!confirmed)
        {
            return CalendarAIEventResult.Preview(
                existing.Id,
                existing.CalendarId,
                existing.Title,
                existing.StartUtc,
                existing.EndUtc,
                existing.StartUtc,
                existing.EndUtc,
                "cancel");
        }

        var result = await _calendarEventAppService.UpdateAsync(eventId, new CreateUpdateCalendarEventDto
        {
            CalendarId = existing.CalendarId,
            Title = existing.Title,
            StartUtc = existing.StartUtc,
            EndUtc = existing.EndUtc,
            IsAllDay = existing.IsAllDay,
            TimeZoneId = existing.TimeZoneId,
            Location = existing.Location,
            Description = existing.Description,
            Color = existing.Color,
            Status = EventStatus.Cancelled,
            AvailabilityCalendarId = existing.AvailabilityCalendarId,
            SourceType = existing.SourceType,
            SourceId = existing.SourceId,
            RecurrenceRule = existing.RecurrenceRule,
            ExtraProperties = existing.ExtraProperties
        });

        return CalendarAIEventResult.From(result);
    }
}

public class CalendarMoveOccurrenceTool : CalendarAIToolBase
{
    private readonly ICalendarEventAppService _calendarEventAppService;

    public CalendarMoveOccurrenceTool(ICalendarEventAppService calendarEventAppService)
    {
        _calendarEventAppService = calendarEventAppService;
    }

    public override string Name => CalendarAIToolNames.MoveOccurrence;

    public AgentActionEffect Effect => AgentActionEffect.Write;

    public override string Description => "Moves a recurring event occurrence only when eventId and originalStartUtc are known from tool results, not guesses. Users may ask in Farsi; when they do, interpret Farsi relative-date words and report dates in the Jalali calendar unless the user asks otherwise. If the user identifies the event by title or conversation, first call calendar.search_events. Before interpreting relative dates or next working-day requests, call calendar.get_current_time. Preserve the original duration unless the user asks otherwise. Convert requested local move time to UTC using the event or calendar timezone. Report success only from the returned event.";

    public override string ParameterSchema => CalendarAIToolSchemas.MoveOccurrence;

    public override async Task<SufiAIToolExecutionResult> ExecuteAsync(
        SufiAIToolExecutionContext context,
        Dictionary<string, object?> parameters,
        CancellationToken cancellationToken = default)
    {
        var input = ReadInput<CalendarAIMoveOccurrenceInput>(parameters);
        return await SuccessAsync(await MoveOccurrenceAsync(
            input.EventId,
            input.OriginalStartUtc,
            input.MovedStartUtc,
            input.MovedEndUtc,
            input.ThisAndFollowing,
            input.Confirmed,
            cancellationToken));
    }

    [SufiAiMcpTool(CalendarAIToolNames.MoveOccurrence, "Moves a recurring event occurrence only when eventId and originalStartUtc are known from tool results, not guesses. Users may ask in Farsi; when they do, interpret Farsi relative-date words and report dates in the Jalali calendar unless the user asks otherwise. If the user identifies the event by title or conversation, first call calendar.search_events. Before interpreting relative dates or next working-day requests, call calendar.get_current_time. Preserve the original duration unless the user asks otherwise. Convert requested local move time to UTC using the event or calendar timezone. Report success only from the returned event.", Effect = AgentActionEffect.Write)]
    public virtual async Task<CalendarAIEventResult> MoveOccurrenceAsync(
        Guid eventId,
        DateTime originalStartUtc,
        DateTime movedStartUtc,
        DateTime movedEndUtc,
        bool thisAndFollowing = false,
        bool confirmed = false,
        CancellationToken cancellationToken = default)
    {
        var existing = await _calendarEventAppService.GetAsync(eventId);
        if (!confirmed)
        {
            return CalendarAIEventResult.Preview(
                existing.Id,
                existing.CalendarId,
                existing.Title,
                existing.StartUtc,
                existing.EndUtc,
                movedStartUtc,
                movedEndUtc,
                "move-occurrence");
        }

        var result = await _calendarEventAppService.MoveOccurrenceAsync(eventId, new MoveOccurrenceDto
        {
            OriginalStartUtc = originalStartUtc,
            MovedStartUtc = movedStartUtc,
            MovedEndUtc = movedEndUtc,
            ThisAndFollowing = thisAndFollowing
        });

        return CalendarAIEventResult.From(result);
    }
}

public class CalendarCancelOccurrenceTool : CalendarAIToolBase
{
    private readonly ICalendarEventAppService _calendarEventAppService;

    public CalendarCancelOccurrenceTool(ICalendarEventAppService calendarEventAppService)
    {
        _calendarEventAppService = calendarEventAppService;
    }

    public override string Name => CalendarAIToolNames.CancelOccurrence;

    public AgentActionEffect Effect => AgentActionEffect.Write;

    public override string Description => "Cancels a recurring event occurrence only when eventId and originalStartUtc are known from tool results, not guesses. If the user identifies the event by title or conversation, first call calendar.search_events. If the user wants to reschedule, create or move the replacement only after the cancel/move tool returns success. Report success only from returned tool data.";

    public override string ParameterSchema => CalendarAIToolSchemas.CancelOccurrence;

    public override async Task<SufiAIToolExecutionResult> ExecuteAsync(
        SufiAIToolExecutionContext context,
        Dictionary<string, object?> parameters,
        CancellationToken cancellationToken = default)
    {
        var input = ReadInput<CalendarAICancelOccurrenceInput>(parameters);
        return await SuccessAsync(await CancelOccurrenceAsync(
            input.EventId,
            input.OriginalStartUtc,
            input.ThisAndFollowing,
            input.Confirmed,
            cancellationToken));
    }

    [SufiAiMcpTool(CalendarAIToolNames.CancelOccurrence, "Cancels a recurring event occurrence only when eventId and originalStartUtc are known from tool results, not guesses. If the user identifies the event by title or conversation, first call calendar.search_events. If the user wants to reschedule, create or move the replacement only after the cancel/move tool returns success. Report success only from returned tool data.", Effect = AgentActionEffect.Write)]
    public virtual async Task<CalendarAIEventResult> CancelOccurrenceAsync(
        Guid eventId,
        DateTime originalStartUtc,
        bool thisAndFollowing = false,
        bool confirmed = false,
        CancellationToken cancellationToken = default)
    {
        var existing = await _calendarEventAppService.GetAsync(eventId);
        if (!confirmed)
        {
            return CalendarAIEventResult.Preview(
                existing.Id,
                existing.CalendarId,
                existing.Title,
                existing.StartUtc,
                existing.EndUtc,
                existing.StartUtc,
                existing.EndUtc,
                "cancel-occurrence");
        }

        var result = await _calendarEventAppService.CancelOccurrenceAsync(eventId, new CancelOccurrenceDto
        {
            OriginalStartUtc = originalStartUtc,
            ThisAndFollowing = thisAndFollowing
        });

        return CalendarAIEventResult.From(result);
    }
}
