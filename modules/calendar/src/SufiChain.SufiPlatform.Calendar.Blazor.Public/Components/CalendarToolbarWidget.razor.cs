using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.Calendar.Availability;
using SufiChain.SufiPlatform.Calendar.Calendars;
using SufiChain.SufiPlatform.Calendar.Events;
using SufiChain.SufiPlatform.Calendar.Permissions;
using SufiChain.SufiBlazor.Utilities.DateUtils;
using SufiChain.SufiPlatform.UI.Blazor.Timing;
using System.Globalization;

namespace SufiChain.SufiPlatform.Calendar.Blazor.Public.Components;

public partial class CalendarToolbarWidget : CalendarPublicComponentBase
{
    [Inject]
    protected ICalendarEventAppService CalendarEventAppService { get; set; } = default!;

    [Inject]
    protected IAvailabilityCalendarAppService AvailabilityCalendarAppService { get; set; } = default!;

    [Inject]
    protected NavigationManager NavigationManager { get; set; } = default!;

    [Inject]
    protected IUserTimeZoneDisplay UserTimeZoneDisplayService { get; set; } = default!;

    private TimeZoneInfo _userZone = UserTimeZoneDisplay.DefaultZone;

    protected bool IsOpen { get; set; }

    protected bool CanUseCalendar { get; set; }

    protected List<EventOccurrenceDto> Agenda { get; } = new();

    protected CalendarDto? PersonalCalendar { get; set; }

    protected string CurrentDateTimeText =>
        CalendarToolbarClock.FormatNow(DateTimeOffset.UtcNow, PersonalCalendar?.TimeZoneId, _userZone.Id, CultureInfo.CurrentUICulture);

    protected override async Task OnInitializedAsync()
    {
        CanUseCalendar = await IsGrantedAsync(CalendarPermissions.Events.Default);
        try
        {
            _userZone = await UserTimeZoneDisplayService.GetAsync();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _userZone = UserTimeZoneDisplay.DefaultZone;
        }
    }

    protected virtual async Task ToggleMenuAsync()
    {
        await SetOpenAsync(!IsOpen);
    }

    protected virtual async Task SetOpenAsync(bool value)
    {
        if (!CanUseCalendar)
        {
            IsOpen = false;
            return;
        }

        IsOpen = value;
        if (value)
        {
            await LoadAgendaAsync();
        }
    }

    protected virtual Task OpenPageAsync()
    {
        IsOpen = false;
        NavigationManager.NavigateTo("/panel/portal/calendar");
        return Task.CompletedTask;
    }

    protected virtual async Task LoadAgendaAsync()
    {
        IsLoading = true;
        Agenda.Clear();

        try
        {
            PersonalCalendar = await AvailabilityCalendarAppService.GetOrCreateMyPersonalCalendarAsync();
            var timeZone = ResolveCalendarTimeZone();
            var calendarNow = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, timeZone).DateTime;
            var localStart = calendarNow.Date;
            var fromUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(localStart, DateTimeKind.Unspecified), timeZone);
            var toUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(localStart.AddDays(1), DateTimeKind.Unspecified), timeZone);
            var result = await CalendarEventAppService.GetOccurrencesAsync(PersonalCalendar.Id, new GetOccurrencesInput
            {
                FromUtc = fromUtc,
                ToUtc = toUtc
            });

            Agenda.AddRange(result.Items.OrderBy(x => x.StartUtc));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // A missing user or a failed personal-calendar lookup must not close the header menu.
            PersonalCalendar = null;
        }
        finally
        {
            IsLoading = false;
        }
    }

    protected virtual string FormatDateTime(DateTime value)
    {
        return SbCalendarHelper.FormatDate(value, null, CultureInfo.CurrentUICulture) + " " + value.ToString("HH:mm", CultureInfo.CurrentUICulture);
    }

    protected virtual string FormatTimeRange(EventOccurrenceDto occurrence)
    {
        var timeZone = ResolveCalendarTimeZone();
        var start = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(occurrence.StartUtc, DateTimeKind.Utc), timeZone);
        var end = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(occurrence.EndUtc, DateTimeKind.Utc), timeZone);
        return $"{start.ToString("HH:mm", CultureInfo.CurrentUICulture)} - {end.ToString("HH:mm", CultureInfo.CurrentUICulture)}";
    }

    protected virtual DateTime GetCalendarNow()
    {
        return TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, ResolveCalendarTimeZone()).DateTime;
    }

    protected virtual TimeZoneInfo ResolveCalendarTimeZone()
    {
        return CalendarToolbarClock.Resolve(PersonalCalendar?.TimeZoneId, _userZone.Id);
    }
}

public static class CalendarToolbarClock
{
    public static TimeZoneInfo Resolve(string? calendarZoneId, string? userZoneId) =>
        CalendarTimeZoneResolver.Resolve(calendarZoneId, string.IsNullOrWhiteSpace(userZoneId)
            ? UserTimeZoneDisplay.DefaultTimeZoneId
            : userZoneId);

    public static string FormatNow(DateTimeOffset utcNow, string? calendarZoneId, string? userZoneId, CultureInfo culture)
    {
        var zone = Resolve(calendarZoneId, userZoneId);
        var local = TimeZoneInfo.ConvertTime(utcNow, zone).DateTime;
        return SbCalendarHelper.FormatDate(local, null, culture)
            + " "
            + local.ToString("HH:mm", culture)
            + " ("
            + zone.Id
            + ")";
    }
}
