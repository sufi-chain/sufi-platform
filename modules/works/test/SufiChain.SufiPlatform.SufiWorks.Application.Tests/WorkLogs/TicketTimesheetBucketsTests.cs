using SufiChain.SufiPlatform.SufiWorks.Ticketing.WorkLogs;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.Tickets;

public class TicketTimesheetBucketsTests
{
    [Fact]
    public void Buckets_sum_hours_and_keep_the_busiest_tickets()
    {
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var person = Guid.NewGuid();
        var rows = new List<TicketWorkLogDto>
        {
            Row(first, "HD-1", person, new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc), 30),
            Row(first, "HD-1", person, new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc), 90),
            Row(second, "HD-2", person, new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc), 15)
        };

        var sheet = TicketTimesheetBuckets.Build(rows, new Dictionary<Guid, string> { [person] = "Ada" });

        sheet.TotalMinutes.ShouldBe(135);
        sheet.TicketCount.ShouldBe(2);
        sheet.ByDay.Count.ShouldBe(2);
        sheet.ByDay[1].Minutes.ShouldBe(105);
        sheet.ByTicket[0].Label.ShouldBe("HD-1");
        sheet.ByTicket[0].Minutes.ShouldBe(120);
        sheet.ByUser.Single().Label.ShouldBe("Ada");
    }

    private static TicketWorkLogDto Row(Guid ticketId, string number, Guid userId, DateTime day, int minutes) => new()
    {
        TicketId = ticketId,
        TicketNumber = number,
        UserId = userId,
        WorkDate = day,
        Minutes = minutes
    };
}
