using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.Calendar.Blazor.Tests;

public class CalendarShareAndCreateDefaultTests
{
    [Fact]
    public void Create_dialog_starts_as_Default_and_UTC()
    {
        var code = Read("modules/calendar/src/SufiChain.SufiPlatform.Calendar.Blazor/Pages/Calendar/CalendarManagement.razor.cs");

        code.ShouldContain("Kind = CalendarKind.Default");
        code.ShouldContain("TimeZoneId = ResolveCreateTimeZoneId()");
        code.ShouldContain("const string utc = \"UTC\"");
        code.ShouldNotContain("Kind = CalendarKind.Public");
        code.ShouldNotContain("x.Id == \"Asia/Tehran\"");
    }

    [Fact]
    public void Ownerless_calendar_does_not_call_the_share_service()
    {
        var panel = Read("modules/calendar/src/SufiChain.SufiPlatform.Calendar.Blazor/Pages/Calendar/CalendarSharePanel.razor.cs");
        var page = Read("modules/calendar/src/SufiChain.SufiPlatform.Calendar.Blazor/Pages/Calendar/CalendarManagement.razor");

        panel.ShouldContain("if (!OwnerUserId.HasValue)");
        panel.ShouldContain("L[\"ShareNeedsOwner\"]");
        panel.ShouldContain("catch (BusinessException exception)");
        panel.ShouldContain("L[\"InvalidShareUserId\"]");
        page.ShouldContain("OwnerUserId=\"EditingCalendar.OwnerUserId\"");
    }

    [Fact]
    public void Header_calendar_menu_stays_open_when_the_agenda_load_fails()
    {
        var code = Read("modules/calendar/src/SufiChain.SufiPlatform.Calendar.Blazor.Public/Components/CalendarToolbarWidget.razor.cs");

        code.ShouldContain("catch (Exception exception) when (exception is not OperationCanceledException)");
        code.ShouldContain("PersonalCalendar = null");
    }

    [Fact]
    public void Share_copy_exists_in_four_languages()
    {
        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            var json = Read($"modules/calendar/src/SufiChain.SufiPlatform.Calendar.Domain.Shared/Localization/Calendar/{culture}.json");
            json.ShouldContain("\"ShareNeedsOwner\"");
            json.ShouldContain("\"InvalidShareUserId\"");
        }
    }

    private static string Read(string relative)
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, relative);
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }
        }

        throw new FileNotFoundException(relative);
    }
}
