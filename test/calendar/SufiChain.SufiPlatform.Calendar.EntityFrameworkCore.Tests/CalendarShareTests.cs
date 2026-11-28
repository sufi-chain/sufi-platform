using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Shouldly;
using SufiChain.SufiPlatform.Calendar.Calendars;
using SufiChain.SufiPlatform.Calendar.Events;
using SufiChain.SufiPlatform.Calendar.Permissions;
using Volo.Abp;
using Volo.Abp.Security.Claims;
using Xunit;

namespace SufiChain.SufiPlatform.Calendar.EntityFrameworkCore;

public class CalendarShareTests : CalendarEntityFrameworkCoreTestBase
{
    private static readonly DateTime StartUtc = new(2026, 9, 8, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task CalendarShare_Grant_ReadOnlyUserCanViewCannotEdit()
    {
        var ownerId = Guid.NewGuid();
        var granteeId = Guid.NewGuid();
        var calendarId = await CreatePersonalCalendarAsync(ownerId);
        var accessor = GetRequiredService<ICurrentPrincipalAccessor>();
        var events = GetRequiredService<ICalendarEventAppService>();
        var shares = GetRequiredService<ICalendarShareAppService>();
        Guid eventId;
        CalendarShareDto granted;
        using (accessor.Change(Principal(ownerId)))
        {
            eventId = (await events.CreateAsync(NewEvent(calendarId))).Id;
            granted = await shares.GrantAsync(calendarId, new GrantCalendarShareInput { UserId = granteeId });
        }

        granted.UserId.ShouldBe(granteeId);

        using (accessor.Change(Principal(granteeId)))
        {
            (await events.GetAsync(eventId)).Title.ShouldBe("Planning");
            var error = await Should.ThrowAsync<BusinessException>(() => events.UpdateAsync(eventId, NewEvent(calendarId)));
            error.Code.ShouldBe(CalendarErrorCodes.CalendarShareReadOnly);
        }
    }

    [Fact]
    public async Task CalendarShare_Revoke_RemovesAccess()
    {
        var ownerId = Guid.NewGuid();
        var granteeId = Guid.NewGuid();
        var calendarId = await CreatePersonalCalendarAsync(ownerId);
        var shares = GetRequiredService<ICalendarShareAppService>();
        var accessor = GetRequiredService<ICurrentPrincipalAccessor>();
        CalendarShareDto granted;
        using (accessor.Change(Principal(ownerId)))
        {
            granted = await shares.GrantAsync(calendarId, new GrantCalendarShareInput { UserId = granteeId });
        }
        var events = GetRequiredService<ICalendarEventAppService>();
        Guid eventId;
        using (accessor.Change(Principal(ownerId)))
        {
            eventId = (await events.CreateAsync(NewEvent(calendarId))).Id;
        }

        using (accessor.Change(Principal(ownerId)))
        {
            await shares.RevokeAsync(calendarId, granted.Id);
        }

        using (accessor.Change(Principal(granteeId)))
        {
            var error = await Should.ThrowAsync<BusinessException>(() => events.GetAsync(eventId));
            error.Code.ShouldBe(CalendarErrorCodes.CalendarNotAccessible);
        }
    }

    [Fact]
    public void CalendarShare_RequiresSharePermission()
    {
        var authorize = typeof(CalendarShareAppService).GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .Single();
        authorize.Policy.ShouldBe(CalendarPermissions.Calendars.Share);
    }

    [Fact]
    public void CalendarShare_Api_IsUnauthorizedWithoutShare()
    {
        var source = Read("modules/calendar/src/SufiChain.SufiPlatform.Calendar.HttpApi/Controllers/CalendarShareController.cs");
        source.ShouldContain("[Authorize(CalendarPermissions.Calendars.Share)]");
        source.ShouldContain("[Route(\"{calendarId}/shares\")]");
    }

    [Fact]
    public async Task CalendarShare_NonOwner_CannotShareAPrivateCalendar()
    {
        var ownerId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var granteeId = Guid.NewGuid();
        var calendarId = await CreatePersonalCalendarAsync(ownerId);
        var shares = GetRequiredService<ICalendarShareAppService>();
        var accessor = GetRequiredService<ICurrentPrincipalAccessor>();

        using (accessor.Change(Principal(otherId)))
        {
            var grant = await Should.ThrowAsync<BusinessException>(() =>
                shares.GrantAsync(calendarId, new GrantCalendarShareInput { UserId = granteeId }));
            grant.Code.ShouldBe(CalendarErrorCodes.CalendarNotAccessible);

            var list = await Should.ThrowAsync<BusinessException>(() => shares.GetListAsync(calendarId));
            list.Code.ShouldBe(CalendarErrorCodes.CalendarNotAccessible);
        }
    }

    [Fact]
    public async Task CalendarShare_Grant_RejectsUserOutsideTheCurrentTenant()
    {
        var ownerId = Guid.NewGuid();
        var missingUserId = Guid.NewGuid();
        var foreignUserId = Guid.NewGuid();
        var calendarId = await CreatePersonalCalendarAsync(ownerId);
        var rules = GetRequiredService<CalendarShareTestUserRules>();
        rules.MissingUserId = missingUserId;
        rules.ForeignUserId = foreignUserId;
        var shares = GetRequiredService<ICalendarShareAppService>();
        var accessor = GetRequiredService<ICurrentPrincipalAccessor>();

        using (accessor.Change(Principal(ownerId)))
        {
            var missing = await Should.ThrowAsync<BusinessException>(() =>
                shares.GrantAsync(calendarId, new GrantCalendarShareInput { UserId = missingUserId }));
            missing.Code.ShouldBe(CalendarErrorCodes.CalendarShareUserNotInTenant);

            var foreign = await Should.ThrowAsync<BusinessException>(() =>
                shares.GrantAsync(calendarId, new GrantCalendarShareInput { UserId = foreignUserId }));
            foreign.Code.ShouldBe(CalendarErrorCodes.CalendarShareUserNotInTenant);
        }
    }

    [Fact]
    public async Task CalendarShare_Revoke_FailsAcrossTenants()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var granteeId = Guid.NewGuid();
        var shares = GetRequiredService<ICalendarShareAppService>();
        var accessor = GetRequiredService<ICurrentPrincipalAccessor>();
        Guid calendarId;
        Guid shareId;

        using (CurrentTenant.Change(tenantA))
        {
            calendarId = await CreatePersonalCalendarAsync(ownerId);
            using (accessor.Change(Principal(ownerId)))
            {
                shareId = (await shares.GrantAsync(calendarId, new GrantCalendarShareInput { UserId = granteeId })).Id;
            }
        }

        using (CurrentTenant.Change(tenantB))
        {
            using (accessor.Change(Principal(ownerId)))
            {
                var error = await Should.ThrowAsync<BusinessException>(() => shares.RevokeAsync(calendarId, shareId));
                error.Code.ShouldBe(CalendarErrorCodes.CalendarNotAccessible);
            }
        }

        using (CurrentTenant.Change(tenantA))
        {
            (await GetRequiredService<Volo.Abp.Domain.Repositories.IRepository<CalendarShare, Guid>>().FindAsync(shareId))
                .ShouldNotBeNull();
        }
    }

    [Fact]
    public async Task CalendarShare_DeleteCalendar_RemovesShares()
    {
        var ownerId = Guid.NewGuid();
        var granteeId = Guid.NewGuid();
        var calendarId = await CreatePersonalCalendarAsync(ownerId);
        var shares = GetRequiredService<ICalendarShareAppService>();
        var accessor = GetRequiredService<ICurrentPrincipalAccessor>();
        Guid shareId;
        using (accessor.Change(Principal(ownerId)))
        {
            shareId = (await shares.GrantAsync(calendarId, new GrantCalendarShareInput { UserId = granteeId })).Id;
            await GetRequiredService<Availability.IAvailabilityCalendarAppService>().DeleteAsync(calendarId);
        }

        (await GetRequiredService<Volo.Abp.Domain.Repositories.IRepository<CalendarShare, Guid>>().FindAsync(shareId))
            .ShouldBeNull();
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
