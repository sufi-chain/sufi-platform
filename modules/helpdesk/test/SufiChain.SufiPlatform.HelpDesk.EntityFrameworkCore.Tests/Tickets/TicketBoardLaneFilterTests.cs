using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore.Search;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

public class TicketBoardLaneFilterTests
{
    [Fact]
    public async Task Saved_query_is_applied_together_with_due_date_and_ticket_ids()
    {
        var workflow = DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid);
        var highSoon = Ticket(workflow, "HD-1", TicketPriority.High, new DateTime(2026, 6, 2, 0, 0, 0, DateTimeKind.Utc));
        var lowSoon = Ticket(workflow, "HD-2", TicketPriority.Low, new DateTime(2026, 6, 2, 0, 0, 0, DateTimeKind.Utc));
        var highLater = Ticket(workflow, "HD-3", TicketPriority.High, new DateTime(2026, 8, 2, 0, 0, 0, DateTimeKind.Utc));
        var compiled = await TicketJqlCompiler.CompileAsync(
            "priority = High",
            new TicketJqlBindContext { UtcNow = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc) },
            customFields: null);
        compiled.Success.ShouldBeTrue();

        var filtered = TicketBoardColumnFilter.Apply(
            new[] { highSoon, lowSoon, highLater }.AsQueryable(),
            [highSoon.Id, lowSoon.Id, highLater.Id],
            new DateTime(2026, 6, 8, 0, 0, 0, DateTimeKind.Utc));
        var predicate = EfCoreTicketJqlTranslator.Translate(compiled.Filter).Compile();
        var numbers = filtered.Where(ticket => predicate(ticket)).Select(ticket => ticket.Number).ToList();

        numbers.ShouldBe(["HD-1"]);
    }

    private static Ticket Ticket(TicketWorkflow workflow, string number, TicketPriority priority, DateTime due)
    {
        var ticket = new Ticket(Guid.NewGuid(), number, number, "Body", priority, null, null, null, workflow);
        ticket.SetDueDate(due);
        return ticket;
    }
}
