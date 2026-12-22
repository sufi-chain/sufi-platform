using System.Security.Claims;
using Shouldly;
using SufiChain.SufiPlatform.Calendar.Calendars;
using SufiChain.SufiPlatform.Calendar.Events;
using SufiChain.SufiPlatform.Calendar.FreeBusy;
using Volo.Abp;
using Volo.Abp.Security.Claims;
using Xunit;

namespace SufiChain.SufiPlatform.Calendar.EntityFrameworkCore;

public class CalendarFreeBusyAndRsvpTests : CalendarEntityFrameworkCoreTestBase
{
    private static readonly DateTime StartUtc = new(2026, 9, 8, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task FreeBusy_Rejects_A_Hidden_Personal_Calendar()
    {
        var ownerId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var calendarId = await CreatePersonalCalendarAsync(ownerId);
        var accessor = GetRequiredService<ICurrentPrincipalAccessor>();
        var freeBusy = GetRequiredService<IFreeBusyAppService>();

        using (accessor.Change(Principal(otherId)))
        {
            var error = await Should.ThrowAsync<BusinessException>(() =>
                freeBusy.GetFreeBusyAsync(new GetFreeBusyInput
                {
                    CalendarIds = [calendarId],
                    FromUtc = StartUtc,
                    ToUtc = StartUtc.AddHours(8)
                }));
            error.Code.ShouldBe(CalendarErrorCodes.CalendarNotAccessible);
        }
    }

    [Fact]
    public async Task Shared_Attendee_Can_Set_Own_Rsvp()
    {
        var ownerId = Guid.NewGuid();
        var granteeId = Guid.NewGuid();
        var calendarId = await CreatePersonalCalendarAsync(ownerId);
        var accessor = GetRequiredService<ICurrentPrincipalAccessor>();
        var events = GetRequiredService<ICalendarEventAppService>();
        var shares = GetRequiredService<ICalendarShareAppService>();
        Guid eventId;
        Guid attendeeId;

        using (accessor.Change(Principal(ownerId)))
        {
            eventId = (await events.CreateAsync(NewEvent(calendarId))).Id;
            var withAttendee = await events.AddAttendeeAsync(eventId, new CreateEventAttendeeDto
            {
                UserId = granteeId,
                DisplayName = "Guest",
                Role = AttendeeRole.Required
            });
            attendeeId = withAttendee.Attendees.Single(x => x.UserId == granteeId).Id;
            await shares.GrantAsync(calendarId, new GrantCalendarShareInput { UserId = granteeId });
        }

        using (accessor.Change(Principal(granteeId)))
        {
            var updated = await events.SetRsvpAsync(eventId, attendeeId, RsvpStatus.Accepted);
            updated.Attendees.Single(x => x.Id == attendeeId).RsvpStatus.ShouldBe(RsvpStatus.Accepted);

            var editError = await Should.ThrowAsync<BusinessException>(() =>
                events.UpdateAsync(eventId, NewEvent(calendarId)));
            editError.Code.ShouldBe(CalendarErrorCodes.CalendarShareReadOnly);
        }
    }

    private async Task<Guid> CreatePersonalCalendarAsync(Guid ownerId)
    {
        var id = Guid.NewGuid();
        await WithUnitOfWorkAsync(async () =>
            await GetRequiredService<ICalendarRepository>().InsertAsync(
                new Calendars.Calendar(id, CurrentTenant.Id, "Personal", CalendarKind.Personal, "UTC", ownerId),
                autoSave: true));
        return id;
    }

    private static ClaimsPrincipal Principal(Guid id) => new(new ClaimsIdentity(
        [new Claim(AbpClaimTypes.UserId, id.ToString())],
        "CalendarTests"));

    private static CreateUpdateCalendarEventDto NewEvent(Guid calendarId) => new()
    {
        CalendarId = calendarId,
        Title = "Planning",
        StartUtc = StartUtc,
        EndUtc = StartUtc.AddHours(1),
        TimeZoneId = "UTC"
    };
}
