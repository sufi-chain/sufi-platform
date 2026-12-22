using System;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.Calendar.Calendars;

public class CalendarTimeZoneInvariantTests
{
    [Fact]
    public void Should_Reject_Unknown_Time_Zone_Without_A_Framework_Exception()
    {
        var calendar = new Calendar(Guid.NewGuid(), null, "Work", CalendarKind.Personal, "UTC", Guid.NewGuid());

        var exception = Should.Throw<BusinessException>(() => calendar.SetTimeZone("Not/AZone"));

        exception.Code.ShouldBe(CalendarErrorCodes.InvalidTimeZone);
        calendar.TimeZoneId.ShouldBe("UTC");
    }

    [Fact]
    public void Should_Reject_Unknown_Time_Zone_On_Create()
    {
        var exception = Should.Throw<BusinessException>(() =>
            new Calendar(Guid.NewGuid(), null, "Work", CalendarKind.Personal, "Not/AZone", Guid.NewGuid()));

        exception.Code.ShouldBe(CalendarErrorCodes.InvalidTimeZone);
    }
}
