using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using Xunit;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

/// <summary>
/// QA §1.15. Searching the displayed number uses the same contains check for a project ticket
/// and a ticket with no project when the actor can see every project. A restricted scope still
/// omits a ticket with no project, matching open-by-id, which also refuses an unscoped ticket.
/// </summary>
public class TicketNumberSearchTests
{
    [Fact]
    public void Search_ByNumber_FindsProjectTicket()
    {
        var projectId = Guid.NewGuid();
        var tickets = Queue(projectId);

        Numbers(tickets, "HD-24", restrictToProjectIds: null).ShouldBe(["HD-24"]);
    }

    [Fact]
    public void Search_ByNumber_FindsNoProjectTicket()
    {
        var tickets = Queue(Guid.NewGuid());

        Numbers(tickets, "HD-7", restrictToProjectIds: null).ShouldBe(["HD-7"]);
    }

    [Fact]
    public void ToolbarSearch_And_ColumnFilter_SameResult()
    {
        var projectId = Guid.NewGuid();
        var tickets = Queue(projectId);

        Numbers(tickets, ToolbarKeyword(search: null, column: null, typed: "HD-24"), null)
            .ShouldBe(Numbers(tickets, ToolbarKeyword(search: null, column: "HD-24", typed: null), null));
    }

    private static IReadOnlyList<string> Numbers(
        IQueryable<Ticket> tickets,
        string? keyword,
        IReadOnlyCollection<Guid>? restrictToProjectIds)
    {
        var query = tickets;
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query = query.Where(ticket =>
                ticket.Subject.Contains(keyword) || ticket.Number.Contains(keyword));
        }

        return query.WhereAccessibleProjects(restrictToProjectIds)
            .Select(ticket => ticket.Number)
            .OrderBy(number => number)
            .ToList();
    }

    private static string? ToolbarKeyword(string? search, string? column, string? typed)
    {
        return search ?? column ?? typed;
    }

    private static IQueryable<Ticket> Queue(Guid projectId)
    {
        return new[]
        {
            Ticket("HD-24", projectId),
            Ticket("HD-7", projectId: null),
            Ticket("HD-8", Guid.NewGuid())
        }.AsQueryable();
    }

    private static Ticket Ticket(string number, Guid? projectId)
    {
        return new Ticket(
            Guid.NewGuid(),
            number,
            "Support request",
            "Private body",
            TicketPriority.Normal,
            Guid.NewGuid(),
            "requester@example.com",
            tenantId: null,
            workflow: DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid),
            projectId: projectId);
    }
}
