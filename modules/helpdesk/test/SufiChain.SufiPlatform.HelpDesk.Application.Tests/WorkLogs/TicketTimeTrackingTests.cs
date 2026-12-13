using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.WorkLogs;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Tickets;

public class TicketTimeTrackingTests
{
    [Fact]
    public void Minutes_must_be_positive_and_inside_the_cap()
    {
        Should.Throw<BusinessException>(() => TicketTimeTracking.RequireMinutes(0)).Code.ShouldBe(TicketingErrorCodes.WorkLogMinutesInvalid);
        Should.Throw<BusinessException>(() => TicketTimeTracking.RequireMinutes(-5)).Code.ShouldBe(TicketingErrorCodes.WorkLogMinutesInvalid);
        Should.Throw<BusinessException>(() => TicketTimeTracking.RequireMinutes(TicketingConsts.MaxWorkLogMinutes + 1))
            .Code.ShouldBe(TicketingErrorCodes.WorkLogMinutesInvalid);
        TicketTimeTracking.RequireMinutes(30).ShouldBe(30);
    }

    [Fact]
    public void Work_date_is_a_utc_day_inside_1970_to_2100()
    {
        var date = TicketTimeTracking.NormalizeWorkDate(new DateTime(2026, 12, 3, 18, 4, 0, DateTimeKind.Utc));
        date.ShouldBe(new DateTime(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc));
        Should.Throw<BusinessException>(() => TicketTimeTracking.NormalizeWorkDate(new DateTime(1969, 12, 31, 0, 0, 0, DateTimeKind.Utc)))
            .Code.ShouldBe(TicketingErrorCodes.WorkLogDateInvalid);
    }

    [Fact]
    public void A_work_log_requires_a_user_and_revise_keeps_that_user()
    {
        Should.Throw<BusinessException>(() => TicketTimeTracking.RequireUser(Guid.Empty)).Code.ShouldBe(TicketingErrorCodes.WorkLogUserRequired);
        var userId = Guid.NewGuid();
        var log = new TicketWorkLog(Guid.NewGuid(), null, Guid.NewGuid(), userId, new DateTime(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc), 15, "  note  ");
        log.Revise(new DateTime(2026, 12, 4, 9, 0, 0, DateTimeKind.Utc), 20, null);
        log.UserId.ShouldBe(userId);
        log.Minutes.ShouldBe(20);
        log.Note.ShouldBeNull();
        log.WorkDate.ShouldBe(new DateTime(2026, 12, 4, 0, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void Remaining_estimate_decrements_and_floors_at_zero_unless_the_caller_sets_it()
    {
        TicketTimeTracking.NextRemaining(40, 15, false, null).ShouldBe(25);
        TicketTimeTracking.NextRemaining(10, 30, false, null).ShouldBe(0);
        TicketTimeTracking.NextRemaining(null, 30, false, 5).ShouldBeNull();
        TicketTimeTracking.NextRemaining(40, 15, true, 12).ShouldBe(12);
        TicketTimeTracking.NextRemaining(40, 15, true, null).ShouldBeNull();
        TicketTimeTracking.Sum([10, 20]).ShouldBe(30);
        Should.Throw<BusinessException>(() => TicketTimeTracking.Sum([-1])).Code.ShouldBe(TicketingErrorCodes.WorkLogMinutesInvalid);
    }

    [Fact]
    public void Ticket_time_fields_reject_negative_minutes()
    {
        var ticket = new Ticket(
            Guid.NewGuid(),
            "T-13",
            "Time",
            "Minutes stay on the ticket",
            TicketPriority.Normal,
            Guid.NewGuid(),
            "qa@offline.test",
            null,
            DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid));

        ticket.SetRemainingEstimateMinutes(90);
        ticket.SetTimeSpentMinutes(15);
        ticket.RemainingEstimateMinutes.ShouldBe(90);
        ticket.TimeSpentMinutes.ShouldBe(15);
        ticket.SetRemainingEstimateMinutes(null);
        ticket.RemainingEstimateMinutes.ShouldBeNull();
        Should.Throw<BusinessException>(() => ticket.SetRemainingEstimateMinutes(-1)).Code.ShouldBe(TicketingErrorCodes.WorkLogMinutesInvalid);
        Should.Throw<BusinessException>(() => ticket.SetTimeSpentMinutes(-1)).Code.ShouldBe(TicketingErrorCodes.WorkLogMinutesInvalid);
    }

    [Fact]
    public void New_permissions_are_part_of_the_seed_list()
    {
        TicketingPermissions.GetAll().ShouldContain(TicketingPermissions.LogWork);
        TicketingPermissions.GetAll().ShouldContain(TicketingPermissions.ManageVersions);
    }
}
