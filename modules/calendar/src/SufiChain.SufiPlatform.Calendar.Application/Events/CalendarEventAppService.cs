using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Validation;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Calendar;
using SufiChain.SufiPlatform.Calendar.Calendars;
using Volo.Abp.Settings;
using SufiChain.SufiPlatform.Calendar.Localization;
using SufiChain.SufiPlatform.Calendar.Permissions;
using SufiChain.SufiPlatform.Calendar.Scheduling;
using Volo.Abp.Linq;

namespace SufiChain.SufiPlatform.Calendar.Events;

public class CalendarEventAppService : SufiApplicationService, ICalendarEventAppService
{
    private readonly ICalendarEventRepository _eventRepository;
    private readonly ICalendarEventService _calendarEventService;
    private readonly ICalendarRepository _calendarRepository;
    private readonly IAsyncQueryableExecuter _asyncExecuter;
    private readonly ICalendarOccurrenceExpansionCache _occurrenceCache;
    private readonly CalendarShareGuard _shareGuard;

    public CalendarEventAppService(
        ICalendarEventRepository eventRepository,
        ICalendarEventService calendarEventService,
        ICalendarRepository calendarRepository,
        IAsyncQueryableExecuter asyncExecuter,
        ICalendarOccurrenceExpansionCache occurrenceCache,
        CalendarShareGuard shareGuard)
    {
        _eventRepository = eventRepository;
        _calendarEventService = calendarEventService;
        _calendarRepository = calendarRepository;
        _asyncExecuter = asyncExecuter;
        _occurrenceCache = occurrenceCache;
        _shareGuard = shareGuard;
    }

    public virtual async Task<CalendarEventDto> GetAsync(Guid id)
    {
        await CheckPolicyAsync(CalendarPermissions.Events.Default);
        var calendarEvent = await _eventRepository.GetAsync(id, includeDetails: true);
        await EnsureCanSeeCalendarAsync(calendarEvent.CalendarId);
        return CalendarEventDtoMapper.ToDto(calendarEvent);
    }

   public virtual async Task<PagedResultDto<CalendarEventDto>> GetListAsync(GetEventListInput input)
   {
       await CheckPolicyAsync(CalendarPermissions.Events.Default);

       var query = await _eventRepository.WithDetailsAsync();
       query = await ApplyVisibilityFilterAsync(query);
        var inheritedCalendarIds = input.CalendarId.HasValue
            ? await _calendarRepository.GetInheritedCalendarIdsAsync(input.CalendarId.Value)
            : new List<Guid>();
        query = ApplyFilter(query, input, inheritedCalendarIds);
       var totalCount = await _asyncExecuter.CountAsync(query);
       var items = await _asyncExecuter.ToListAsync(query.Skip(input.SkipCount).Take(input.MaxResultCount));
       return new PagedResultDto<CalendarEventDto>(totalCount, items.Select(CalendarEventDtoMapper.ToDto).ToList());
   }

    public virtual async Task<ListResultDto<CalendarEventDto>> GetEventsBySourceAsync(string sourceType, string sourceId)
    {
        await CheckPolicyAsync(CalendarPermissions.Events.Default);
        var events = await _eventRepository.GetListBySourceAsync(sourceType, sourceId);
        var visibleCalendarIds = await GetVisibleCalendarIdsAsync();
        return new ListResultDto<CalendarEventDto>(events
            .Where(x => visibleCalendarIds.Contains(x.CalendarId))
            .Select(CalendarEventDtoMapper.ToDto)
            .ToList());
    }

    public virtual async Task<CalendarEventDto> CreateAsync(CreateUpdateCalendarEventDto input)
    {
        await CheckPolicyAsync(CalendarPermissions.Events.Create);
        EnsureTimeRange(input);
        input.TimeZoneId = await ResolveTimeZoneIdAsync(input.TimeZoneId);
        await EnsureCanEditCalendarAsync(input.CalendarId);

        var calendarEvent = new CalendarEvent(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            input.CalendarId,
            input.Title,
            input.StartUtc,
            input.EndUtc,
            input.IsAllDay,
            input.TimeZoneId,
            input.Status,
            input.AvailabilityCalendarId,
            input.Location,
            input.Description,
            input.Color,
            input.SourceType,
            input.SourceId);

        CopyExtraProperties(input.ExtraProperties, calendarEvent.ExtraProperties);
        if (!string.IsNullOrWhiteSpace(input.RecurrenceRule))
        {
            calendarEvent.SetRecurrence(GuidGenerator.Create(), input.RecurrenceRule);
        }

        foreach (var attendee in input.Attendees)
        {
            calendarEvent.AddAttendee(new EventAttendee(
                GuidGenerator.Create(),
                calendarEvent.Id,
                attendee.UserId,
                attendee.Email,
                attendee.DisplayName,
                attendee.Role));
        }

        foreach (var reminder in input.Reminders)
        {
            calendarEvent.AddReminder(new EventReminder(
                GuidGenerator.Create(),
                calendarEvent.Id,
                reminder.Offset,
                reminder.Channel,
                reminder.AttendeeId));
        }

        calendarEvent.NotifyChanged();
        await _eventRepository.InsertAsync(calendarEvent, autoSave: true);
        await _occurrenceCache.RemoveAsync(calendarEvent.CalendarId, calendarEvent.TenantId);
        return CalendarEventDtoMapper.ToDto(calendarEvent);
    }

    public virtual async Task<CalendarEventDto> UpdateAsync(Guid id, CreateUpdateCalendarEventDto input)
    {
        await CheckPolicyAsync(CalendarPermissions.Events.Update);
        EnsureTimeRange(input);
        input.TimeZoneId = await ResolveTimeZoneIdAsync(input.TimeZoneId);

        var calendarEvent = await _eventRepository.GetAsync(id, includeDetails: true);
        await EnsureCanEditCalendarAsync(calendarEvent.CalendarId);
        await EnsureCanEditCalendarAsync(input.CalendarId);
        calendarEvent.SetTitle(input.Title);
        calendarEvent.SetTimeRange(input.StartUtc, input.EndUtc, input.IsAllDay, input.TimeZoneId);
        calendarEvent.SetStatus(input.Status);
        calendarEvent.SetAvailabilityCalendar(input.AvailabilityCalendarId);
        calendarEvent.SetDetails(input.Location, input.Description, input.Color);
        calendarEvent.AttachSource(input.SourceType, input.SourceId);
        CopyExtraProperties(input.ExtraProperties, calendarEvent.ExtraProperties);

        if (string.IsNullOrWhiteSpace(input.RecurrenceRule))
        {
            calendarEvent.ClearRecurrence();
        }
        else
        {
            calendarEvent.SetRecurrence(calendarEvent.RecurrenceRule?.Id ?? GuidGenerator.Create(), input.RecurrenceRule);
        }

        // Ensure expansion cache invalidates even if only title/time/details changed.
        calendarEvent.NotifyChanged();
        await _eventRepository.UpdateAsync(calendarEvent, autoSave: true);
        await _occurrenceCache.RemoveAsync(calendarEvent.CalendarId, calendarEvent.TenantId);
        return CalendarEventDtoMapper.ToDto(calendarEvent);
    }

    public virtual async Task DeleteAsync(Guid id)
    {
        // Auth before load: anonymous callers must get 401/403, not a repository 500.
        await CheckPolicyAsync(CalendarPermissions.Events.Default);
        var calendarEvent = await _eventRepository.GetAsync(id);
        await EnsureCanEditCalendarAsync(calendarEvent.CalendarId);
        var calendar = await _calendarRepository.GetAsync(calendarEvent.CalendarId);
        var isOwner = CalendarEventDeleteAccess.IsOwner(
            CurrentUser.Id,
            calendarEvent.CreatorId,
            calendar.OwnerUserId);
        if (!isOwner)
        {
            await EnsureDeletePermissionAsync();
        }

        calendarEvent.NotifyChanged();
        await _eventRepository.DeleteAsync(calendarEvent, autoSave: true);
        await _occurrenceCache.RemoveAsync(calendarEvent.CalendarId, calendarEvent.TenantId);
    }

    public virtual async Task<ListResultDto<EventOccurrenceDto>> GetOccurrencesAsync(Guid calendarId, GetOccurrencesInput input)
    {
        await CheckPolicyAsync(CalendarPermissions.Events.Default);
        await EnsureCanSeeCalendarAsync(calendarId);

        var calendarIds = new[] { calendarId }
            .Concat(await _calendarRepository.GetInheritedCalendarIdsAsync(calendarId))
            .Distinct()
            .ToList();

        // Sequential expand (scoped DbContext is not thread-safe). Each call hits the
        // versioned distributed occurrence cache — inheritance parents are cached independently.
        var occurrences = new List<EventOccurrence>();
        foreach (var id in calendarIds)
        {
            occurrences.AddRange(await _calendarEventService.ExpandAsync(id, input.FromUtc, input.ToUtc));
        }

        var calendarColors = await LoadCalendarColorsAsync(calendarIds);
        return new ListResultDto<EventOccurrenceDto>(
            occurrences
                .OrderBy(x => x.StartUtc)
                .ThenBy(x => x.EndUtc)
                .Select(occurrence =>
                {
                    var dto = CalendarEventDtoMapper.ToDto(occurrence);
                    if (string.IsNullOrWhiteSpace(dto.Color) &&
                        calendarColors.TryGetValue(occurrence.CalendarId, out var calendarColor))
                    {
                        dto.Color = calendarColor;
                    }

                    return dto;
                })
                .ToList());
    }

    protected virtual async Task<Dictionary<Guid, string>> LoadCalendarColorsAsync(IReadOnlyList<Guid> calendarIds)
    {
        if (calendarIds.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        var query = await _calendarRepository.GetQueryableAsync();
        var calendars = await _asyncExecuter.ToListAsync(
            query.Where(x => calendarIds.Contains(x.Id)).Select(x => new { x.Id, x.Color, x.Kind }));

        return calendars.ToDictionary(
            x => x.Id,
            x => string.IsNullOrWhiteSpace(x.Color)
                ? CalendarConsts.GetDefaultColor(x.Kind)
                : x.Color);
    }

    public virtual async Task<CalendarEventDto> SetRecurrenceAsync(Guid id, string recurrenceRule)
    {
        await CheckPolicyAsync(CalendarPermissions.Events.Update);
        var calendarEvent = await _eventRepository.GetAsync(id, includeDetails: true);
        await EnsureCanEditCalendarAsync(calendarEvent.CalendarId);
        calendarEvent.SetRecurrence(calendarEvent.RecurrenceRule?.Id ?? GuidGenerator.Create(), recurrenceRule);
        await _eventRepository.UpdateAsync(calendarEvent, autoSave: true);
        return CalendarEventDtoMapper.ToDto(calendarEvent);
    }

    public virtual async Task<CalendarEventDto> ClearRecurrenceAsync(Guid id)
    {
        await CheckPolicyAsync(CalendarPermissions.Events.Update);
        var calendarEvent = await _eventRepository.GetAsync(id, includeDetails: true);
        await EnsureCanEditCalendarAsync(calendarEvent.CalendarId);
        calendarEvent.ClearRecurrence();
        await _eventRepository.UpdateAsync(calendarEvent, autoSave: true);
        return CalendarEventDtoMapper.ToDto(calendarEvent);
    }

    public virtual async Task<CalendarEventDto> MoveOccurrenceAsync(Guid id, MoveOccurrenceDto input)
    {
        await CheckPolicyAsync(CalendarPermissions.Events.Update);
        var calendarEvent = await _eventRepository.GetAsync(id, includeDetails: true);
        await EnsureCanEditCalendarAsync(calendarEvent.CalendarId);
        calendarEvent.MoveOccurrence(GuidGenerator.Create(), input.OriginalStartUtc, input.MovedStartUtc, input.MovedEndUtc, input.ThisAndFollowing);
        await _eventRepository.UpdateAsync(calendarEvent, autoSave: true);
        return CalendarEventDtoMapper.ToDto(calendarEvent);
    }

    public virtual async Task<CalendarEventDto> CancelOccurrenceAsync(Guid id, CancelOccurrenceDto input)
    {
        await CheckPolicyAsync(CalendarPermissions.Events.Update);
        var calendarEvent = await _eventRepository.GetAsync(id, includeDetails: true);
        await EnsureCanEditCalendarAsync(calendarEvent.CalendarId);
        calendarEvent.CancelOccurrence(GuidGenerator.Create(), input.OriginalStartUtc, input.ThisAndFollowing);
        await _eventRepository.UpdateAsync(calendarEvent, autoSave: true);
        return CalendarEventDtoMapper.ToDto(calendarEvent);
    }

    public virtual async Task<CalendarEventDto> AddAttendeeAsync(Guid id, CreateEventAttendeeDto input)
    {
        await CheckPolicyAsync(CalendarPermissions.Events.ManageAttendees);
        var calendarEvent = await _eventRepository.GetAsync(id, includeDetails: true);
        await EnsureCanEditCalendarAsync(calendarEvent.CalendarId);
        calendarEvent.AddAttendee(new EventAttendee(GuidGenerator.Create(), id, input.UserId, input.Email, input.DisplayName, input.Role));
        await _eventRepository.UpdateAsync(calendarEvent, autoSave: true);
        return CalendarEventDtoMapper.ToDto(calendarEvent);
    }

    public virtual async Task<CalendarEventDto> RemoveAttendeeAsync(Guid id, Guid attendeeId)
    {
        await CheckPolicyAsync(CalendarPermissions.Events.ManageAttendees);
        var calendarEvent = await _eventRepository.GetAsync(id, includeDetails: true);
        await EnsureCanEditCalendarAsync(calendarEvent.CalendarId);
        calendarEvent.RemoveAttendee(attendeeId);
        await _eventRepository.UpdateAsync(calendarEvent, autoSave: true);
        return CalendarEventDtoMapper.ToDto(calendarEvent);
    }

    public virtual async Task<CalendarEventDto> SetRsvpAsync(Guid id, Guid attendeeId, RsvpStatus rsvpStatus)
    {
        await CheckPolicyAsync(CalendarPermissions.Events.Default);
        var calendarEvent = await _eventRepository.GetAsync(id, includeDetails: true);
        await EnsureCanSeeCalendarAsync(calendarEvent.CalendarId);
        var attendee = calendarEvent.Attendees.FirstOrDefault(x => x.Id == attendeeId);
        var isOwnRsvp = CurrentUser.Id.HasValue && attendee?.UserId == CurrentUser.Id;
        if (!isOwnRsvp)
        {
            await EnsureCanEditCalendarAsync(calendarEvent.CalendarId);
        }

        calendarEvent.SetRsvp(attendeeId, rsvpStatus);
        await _eventRepository.UpdateAsync(calendarEvent, autoSave: true);
        return CalendarEventDtoMapper.ToDto(calendarEvent);
    }

    public virtual async Task<CalendarEventDto> AddReminderAsync(Guid id, CreateEventReminderDto input)
    {
        await CheckPolicyAsync(CalendarPermissions.Events.Update);
        var calendarEvent = await _eventRepository.GetAsync(id, includeDetails: true);
        await EnsureCanEditCalendarAsync(calendarEvent.CalendarId);
        calendarEvent.AddReminder(new EventReminder(GuidGenerator.Create(), id, input.Offset, input.Channel, input.AttendeeId));
        await _eventRepository.UpdateAsync(calendarEvent, autoSave: true);
        return CalendarEventDtoMapper.ToDto(calendarEvent);
    }

    public virtual async Task<CalendarEventDto> RemoveReminderAsync(Guid id, Guid reminderId)
    {
        await CheckPolicyAsync(CalendarPermissions.Events.Update);
        var calendarEvent = await _eventRepository.GetAsync(id, includeDetails: true);
        await EnsureCanEditCalendarAsync(calendarEvent.CalendarId);
        calendarEvent.RemoveReminder(reminderId);
        await _eventRepository.UpdateAsync(calendarEvent, autoSave: true);
        return CalendarEventDtoMapper.ToDto(calendarEvent);
    }

    protected virtual IQueryable<CalendarEvent> ApplyFilter(IQueryable<CalendarEvent> query, GetEventListInput input, IReadOnlyList<Guid> inheritedCalendarIds)
    {
        if (input.CalendarId.HasValue)
        {
            var calendarIds = new[] { input.CalendarId.Value }.Concat(inheritedCalendarIds).ToList();
            query = query.Where(x => calendarIds.Contains(x.CalendarId));
        }

        if (input.FromUtc.HasValue && input.ToUtc.HasValue)
        {
            var fromUtc = input.FromUtc.Value;
            var toUtc = input.ToUtc.Value;
            query = query.Where(x =>
                (x.RecurrenceRule == null && x.StartUtc < toUtc && x.EndUtc > fromUtc) ||
                (x.RecurrenceRule != null &&
                 x.StartUtc < toUtc &&
                 (x.RecurrenceRule.UntilUtc == null || x.RecurrenceRule.UntilUtc >= fromUtc)));
        }
        else
        {
            if (input.FromUtc.HasValue)
            {
                var fromUtc = input.FromUtc.Value;
                query = query.Where(x =>
                    (x.RecurrenceRule == null && x.EndUtc > fromUtc) ||
                    (x.RecurrenceRule != null &&
                     (x.RecurrenceRule.UntilUtc == null || x.RecurrenceRule.UntilUtc >= fromUtc)));
            }

            if (input.ToUtc.HasValue)
            {
                var toUtc = input.ToUtc.Value;
                query = query.Where(x => x.StartUtc < toUtc);
            }
        }

        if (!string.IsNullOrWhiteSpace(input.SourceType))
        {
            query = query.Where(x => x.SourceType == input.SourceType);
        }

        if (!string.IsNullOrWhiteSpace(input.SourceId))
        {
            query = query.Where(x => x.SourceId == input.SourceId);
        }

        return query;
    }

    protected virtual async Task<IQueryable<CalendarEvent>> ApplyVisibilityFilterAsync(IQueryable<CalendarEvent> query)
    {
        var visibleCalendarIds = await GetVisibleCalendarIdsAsync();
        return query.Where(x => visibleCalendarIds.Contains(x.CalendarId));
    }

    /// <summary>
    /// An empty or unknown zone uses <see cref="CalendarTiming.SettingName"/> (<c>Abp.Timing.TimeZone</c>).
    /// ABP reads that setting for the current user, then the tenant, then the host. UTC is last.
    /// A zone the host understands, including the slot query value UTC, is kept.
    /// A missing setting must not become an internal error.
    /// </summary>
    protected virtual async Task<string> ResolveTimeZoneIdAsync(string? requested)
    {
        string? configured = null;
        var settings = LazyServiceProvider.LazyGetService<ISettingProvider>();
        if (settings != null)
        {
            try
            {
                configured = await settings.GetOrNullAsync(CalendarTiming.SettingName);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                Logger.LogWarning(exception, "Could not read the ABP timing time zone.");
            }
        }

        return CalendarTiming.ResolveId(requested, configured);
    }

    /// <summary>
    /// End must be after start. The message is the Calendar resource text so the UI
    /// shows a localized validation error instead of a raw exception.
    /// </summary>
    protected virtual void EnsureTimeRange(CreateUpdateCalendarEventDto input)
    {
        if (input.EndUtc > input.StartUtc)
        {
            return;
        }

        var message = LazyServiceProvider
            .LazyGetRequiredService<IStringLocalizer<CalendarResource>>()["InvalidTimeRange"]
            .Value;
        throw new AbpValidationException(message, new List<ValidationResult>
        {
            new(message, new[] { nameof(CreateUpdateCalendarEventDto.StartUtc), nameof(CreateUpdateCalendarEventDto.EndUtc) })
        });
    }

    /// <summary>
    /// A missing delete permission becomes a business error. The UI localizes the code
    /// and does not show <see cref="AbpAuthorizationException"/>.
    /// </summary>
    protected virtual async Task EnsureDeletePermissionAsync()
    {
        if (await AuthorizationService.IsGrantedAsync(CalendarPermissions.Events.Delete))
        {
            return;
        }

        throw new BusinessException(CalendarErrorCodes.DeleteNotAllowed);
    }

    protected virtual async Task EnsureCanEditCalendarAsync(Guid calendarId)
    {
        await EnsureCanSeeCalendarAsync(calendarId);
        var calendar = await _calendarRepository.GetAsync(calendarId);
        await _shareGuard.EnsureCanEditAsync(calendar);
    }

    protected virtual async Task EnsureCanSeeCalendarAsync(Guid calendarId)
    {
        var query = await _calendarRepository.GetQueryableAsync();
        var sharedCalendarIds = await _shareGuard.GetSharedCalendarIdsAsync();
        var canSee = await _asyncExecuter.AnyAsync(GetVisibleCalendarQuery(query, sharedCalendarIds).Where(x => x.Id == calendarId));
        if (!canSee)
        {
            throw new BusinessException(CalendarErrorCodes.CalendarNotAccessible);
        }
    }

    protected virtual async Task<List<Guid>> GetVisibleCalendarIdsAsync()
    {
        var query = await _calendarRepository.GetQueryableAsync();
        var sharedCalendarIds = await _shareGuard.GetSharedCalendarIdsAsync();
        return await _asyncExecuter.ToListAsync(GetVisibleCalendarQuery(query, sharedCalendarIds).Select(x => x.Id));
    }

    protected virtual IQueryable<Calendars.Calendar> GetVisibleCalendarQuery(
        IQueryable<Calendars.Calendar> query,
        IReadOnlyCollection<Guid> sharedCalendarIds)
    {
        var userId = CurrentUser.Id;

        return query.Where(x =>
            x.Kind == CalendarKind.Default ||
            x.Kind == CalendarKind.Public ||
            !x.OwnerUserId.HasValue ||
            (userId.HasValue && x.OwnerUserId == userId.Value) ||
            sharedCalendarIds.Contains(x.Id));
    }

    protected virtual void CopyExtraProperties(IDictionary<string, object?> source, IDictionary<string, object?> target)
    {
        target.Clear();
        foreach (var property in source)
        {
            target[property.Key] = property.Value;
        }
    }
}
