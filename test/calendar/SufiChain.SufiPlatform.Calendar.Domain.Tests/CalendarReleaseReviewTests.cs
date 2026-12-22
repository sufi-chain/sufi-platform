using System.IO;
using System.Text.Json;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.Calendar;

public class CalendarReleaseReviewTests
{
    private static readonly string[] ErrorCodes =
    [
        CalendarErrorCodes.InvalidTimeRange,
        CalendarErrorCodes.DeleteNotAllowed,
        CalendarErrorCodes.OverlappingWorkingHours,
        CalendarErrorCodes.OverlappingExceptionHours,
        CalendarErrorCodes.InheritanceCycleDetected,
        CalendarErrorCodes.CalendarNotAccessible,
        CalendarErrorCodes.CalendarShareReadOnly,
        CalendarErrorCodes.UserRequired,
        CalendarErrorCodes.CalendarShareUserNotInTenant,
        CalendarErrorCodes.CalendarCannotInheritItself,
        CalendarErrorCodes.InheritanceExceedsOneLevel,
        CalendarErrorCodes.CalendarInheritanceNotFound,
        CalendarErrorCodes.InvalidTimeZone,
        CalendarErrorCodes.DefaultCalendarAlreadyExists,
        CalendarErrorCodes.InvalidSource,
        CalendarErrorCodes.InvalidRecurrenceRule,
        CalendarErrorCodes.InvalidExpansionWindow,
        CalendarErrorCodes.InvalidOccurrenceOverride,
        CalendarErrorCodes.EventNotRecurring,
        CalendarErrorCodes.InvalidAttendee,
        CalendarErrorCodes.OrganizerRequired,
        CalendarErrorCodes.InvalidReminderOffset,
        CalendarErrorCodes.InvalidFreeBusyWindow
    ];

    [Theory]
    [InlineData("en")]
    [InlineData("fa")]
    [InlineData("ar")]
    [InlineData("es")]
    public void Error_codes_and_personal_calendar_name_exist(string culture)
    {
        var texts = LoadTexts(culture);
        foreach (var code in ErrorCodes)
        {
            texts.TryGetProperty(code, out var full).ShouldBeTrue($"{culture} is missing {code}");
            full.GetString().ShouldNotBeNullOrWhiteSpace($"{culture}.{code}");
        }

        texts.TryGetProperty(Calendars.CalendarConsts.PersonalCalendarDisplayNameKey, out var personal)
            .ShouldBeTrue($"{culture} is missing {Calendars.CalendarConsts.PersonalCalendarDisplayNameKey}");
        personal.GetString().ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public void Solution_lists_current_calendar_projects()
    {
        var slnx = File.ReadAllText(Find("SufiChain.SufiPlatform.Calendar.slnx", "modules/calendar"));
        slnx.ShouldContain("SufiChain.SufiPlatform.Calendar.Domain");
        slnx.ShouldContain("SufiChain.SufiPlatform.Calendar.Assistant");
        slnx.ShouldContain("SufiChain.SufiPlatform.Calendar.Domain.Tests");
        slnx.ShouldNotContain("SufiChain.SufiAbp.Calendar");
    }

    [Fact]
    public void Fody_weavers_disable_captured_context()
    {
        foreach (var relative in new[]
        {
            "SufiChain.SufiPlatform.Calendar.Domain.Shared/FodyWeavers.xml",
            "SufiChain.SufiPlatform.Calendar.Domain/FodyWeavers.xml",
            "SufiChain.SufiPlatform.Calendar.Application/FodyWeavers.xml",
            "SufiChain.SufiPlatform.Calendar.HttpApi.Client/FodyWeavers.xml",
            "SufiChain.SufiPlatform.Calendar.Blazor.Public/FodyWeavers.xml"
        })
        {
            var xml = File.ReadAllText(Find(relative, "modules/calendar/src"));
            xml.ShouldContain("ContinueOnCapturedContext=\"false\"");
        }
    }

    [Fact]
    public void Calendar_time_zone_uses_the_localized_error_code()
    {
        var source = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.Calendar.Domain/Calendars/Calendar.cs",
            "modules/calendar/src"));
        source.ShouldContain("CalendarTimeZoneResolver.TryFind");
        source.ShouldContain("CalendarErrorCodes.InvalidTimeZone");
        source.ShouldNotContain("FindSystemTimeZoneById");
    }

    [Fact]
    public void Personal_calendar_fallback_stores_the_localization_key()
    {
        var handler = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.Calendar.Domain/Users/UserPersonalCalendarCreationEventHandler.cs",
            "modules/calendar/src"));
        handler.ShouldContain("CalendarConsts.PersonalCalendarDisplayNameKey");
        handler.ShouldNotContain("\"Personal Calendar\"");

        var app = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.Calendar.Application/Availability/AvailabilityCalendarAppService.cs",
            "modules/calendar/src"));
        app.ShouldContain("CalendarConsts.PersonalCalendarDisplayNameKey");
    }

    [Fact]
    public void Http_api_client_registers_dynamic_proxies()
    {
        var source = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.Calendar.HttpApi.Client/SufiCalendarHttpApiClientModule.cs",
            "modules/calendar/src"));
        source.ShouldContain("AddHttpClientProxies");
        source.ShouldContain("AbpHttpClientModule");
    }

    [Fact]
    public void Free_busy_checks_calendar_visibility()
    {
        var source = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.Calendar.Application/FreeBusy/FreeBusyAppService.cs",
            "modules/calendar/src"));
        source.ShouldContain("EnsureVisibleCalendarsAsync");
        source.ShouldContain("CalendarErrorCodes.CalendarNotAccessible");
    }

    [Fact]
    public void Own_rsvp_does_not_require_edit_access()
    {
        var source = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.Calendar.Application/Events/CalendarEventAppService.cs",
            "modules/calendar/src"));
        source.ShouldContain("isOwnRsvp");
        source.ShouldContain("EnsureCanSeeCalendarAsync(calendarEvent.CalendarId)");
    }

    private static JsonElement LoadTexts(string culture)
    {
        var json = File.ReadAllText(Find(
            culture + ".json",
            "modules/calendar/src/SufiChain.SufiPlatform.Calendar.Domain.Shared/Localization/Calendar"));
        using var document = JsonDocument.Parse(json);
        return document.RootElement.GetProperty("texts").Clone();
    }

    private static string Find(string relative, string anchor)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(dir.FullName, anchor, relative);
            if (File.Exists(path))
            {
                return path;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }
}
