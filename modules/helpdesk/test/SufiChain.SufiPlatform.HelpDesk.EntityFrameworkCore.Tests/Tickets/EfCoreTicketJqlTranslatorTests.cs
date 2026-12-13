using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore.Search;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

public class EfCoreTicketJqlTranslatorTests
{
    private static readonly Guid Open = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Done = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid AgentA = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid AgentB = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid Project1 = Guid.Parse("55555555-5555-5555-5555-555555555555");
    private static readonly Guid Project2 = Guid.Parse("66666666-6666-6666-6666-666666666666");

    private readonly List<Probe> _tickets;

    public EfCoreTicketJqlTranslatorTests()
    {
        var workflow = new TicketWorkflow(Guid.NewGuid(), null, TicketWorkflow.DefaultName, null, true);
        workflow.AddStatus(new TicketWorkflowStatus(Open, null, workflow.Id, "open", 0, "#111111", true, false, false, false, false, true, null));
        workflow.AddStatus(new TicketWorkflowStatus(Done, null, workflow.Id, "done", 1, "#222222", false, true, false, false, true, true, null));
        _tickets =
        [
            Probe.Create(workflow, "HD-1", "Printer jam", "Paper stuck", TicketPriority.High, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), AgentA, Project1, Open, TicketChannelOrigin.Web, "a@example.com", null, TicketSlaStatus.OnTrack),
            Probe.Create(workflow, "HD-2", "Password reset", "Reset steps", TicketPriority.Low, new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc), null, Project1, Done, TicketChannelOrigin.Web, null, null, TicketSlaStatus.Paused),
            Probe.Create(workflow, "HD-3", "VIP outage", "Site down", TicketPriority.Critical, new DateTime(2026, 3, 15, 0, 0, 0, DateTimeKind.Utc), AgentB, Project2, Open, TicketChannelOrigin.Email, "vip@example.com", new DateTime(2026, 3, 20, 0, 0, 0, DateTimeKind.Utc), TicketSlaStatus.Breached)
        ];
    }

    [Theory]
    [InlineData("number = \"HD-1\"", "HD-1")]
    [InlineData("number != \"HD-1\"", "HD-2,HD-3")]
    [InlineData("subject ~ \"Password\"", "HD-2")]
    [InlineData("subject ~ \"password\"", "")]
    [InlineData("priority = High", "HD-1")]
    [InlineData("priority IN (High, Critical)", "HD-1,HD-3")]
    [InlineData("priority > Normal", "HD-1,HD-3")]
    [InlineData("NOT priority = Low", "HD-1,HD-3")]
    [InlineData("priority = High OR subject ~ \"Password\"", "HD-1,HD-2")]
    [InlineData("priority = High AND project = \"55555555-5555-5555-5555-555555555555\"", "HD-1")]
    [InlineData("assignee IS EMPTY", "HD-2")]
    [InlineData("assignee IS NOT EMPTY", "HD-1,HD-3")]
    [InlineData("assignee = currentUser()", "HD-1")]
    [InlineData("status = open", "HD-1,HD-3")]
    [InlineData("status = done", "HD-2")]
    [InlineData("channel = Email", "HD-3")]
    [InlineData("sla = Paused", "HD-2")]
    [InlineData("created >= \"2026-02-01\"", "HD-2,HD-3")]
    [InlineData("resolutionDue IS EMPTY", "HD-1,HD-2")]
    [InlineData("requesterContact IS EMPTY", "HD-2")]
    [InlineData("requesterContact ~ \"vip\"", "HD-3")]
    [InlineData("number = \"HD-1\" AND priority = Low", "")]
    public async Task Translator_keeps_each_side_of_a_comparison(string query, string expected)
    {
        var numbers = await MatchAsync(query);
        numbers.ShouldBe(Split(expected));
    }

    [Fact]
    public async Task Order_by_priority_then_created_is_stable()
    {
        var compiled = await CompileAsync("ORDER BY priority DESC, created ASC");
        var ordered = TicketJqlOrdering.Apply(_tickets.AsQueryable(), compiled.Order).Select(ticket => ticket.Number).ToList();
        ordered.ShouldBe(["HD-3", "HD-1", "HD-2"]);
    }

    [Fact]
    public async Task Empty_query_orders_by_creation_time_descending()
    {
        var compiled = await CompileAsync("");
        var ordered = TicketJqlOrdering.Apply(Where(compiled), compiled.Order).Select(ticket => ticket.Number).ToList();
        ordered.ShouldBe(["HD-3", "HD-2", "HD-1"]);
    }

    [Fact]
    public async Task Project_scope_intersects_the_query_and_an_empty_scope_matches_nothing()
    {
        var compiled = await CompileAsync("priority != Low");
        _tickets.AsQueryable().Where(EfCoreTicketJqlTranslator.Translate(compiled.Filter))
            .WhereAccessibleProjects([Project1])
            .Select(ticket => ticket.Number)
            .ShouldBe(["HD-1"]);
        _tickets.AsQueryable().Where(EfCoreTicketJqlTranslator.Translate(compiled.Filter))
            .WhereAccessibleProjects([])
            .ShouldBeEmpty();
    }

    [Fact]
    public async Task Translated_tree_stays_free_of_calls_ef_cannot_translate()
    {
        var compiled = await CompileAsync("subject ~ \"Printer\" AND priority IN (High, Critical) AND created >= \"2026-01-01\"");
        var text = EfCoreTicketJqlTranslator.Translate(compiled.Filter).ToString();
        text.ShouldNotContain("StringComparison");
        text.ShouldNotContain("Invoke");
    }

    private async Task<List<string>> MatchAsync(string query)
    {
        var compiled = await CompileAsync(query);
        compiled.Success.ShouldBeTrue(string.Join(",", compiled.Errors.Select(error => error.Code)));
        return Where(compiled).Select(ticket => ticket.Number).OrderBy(number => number).ToList();
    }

    private IQueryable<Probe> Where(TicketJqlCompilation compiled)
    {
        var predicate = EfCoreTicketJqlTranslator.Translate(compiled.Filter).Compile();
        return _tickets.Where(ticket => predicate(ticket)).AsQueryable();
    }

    private static async Task<TicketJqlCompilation> CompileAsync(string query) =>
        await TicketJqlCompiler.CompileAsync(query, new TicketJqlBindContext
        {
            CurrentUserId = AgentA,
            UtcNow = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            StatusIdsByName = new Dictionary<string, IReadOnlyList<Guid>>(StringComparer.OrdinalIgnoreCase)
            {
                ["open"] = [Open],
                ["done"] = [Done]
            }
        }, customFields: null);

    private static List<string> Split(string expected) =>
        string.IsNullOrEmpty(expected) ? [] : expected.Split(',').OrderBy(number => number).ToList();

    private sealed class Probe : Ticket
    {
        private Probe(Guid id, string number, string subject, string description, TicketPriority priority, TicketWorkflow workflow, Guid? requester, string? contact)
            : base(id, number, subject, description, priority, requester, contact, null, workflow, channelOrigin: TicketChannelOrigin.Web)
        {
        }

        public static Probe Create(
            TicketWorkflow workflow,
            string number,
            string subject,
            string description,
            TicketPriority priority,
            DateTime created,
            Guid? assignee,
            Guid projectId,
            Guid statusId,
            TicketChannelOrigin channel,
            string? contact,
            DateTime? resolutionDue,
            TicketSlaStatus sla)
        {
            var probe = new Probe(Guid.NewGuid(), number, subject, description, priority, workflow, requester: null, contact);
            probe.SetProjectCategory(projectId, null);
            probe.SetSlaDueDates(null, resolutionDue);
            probe.UpdateSlaStatus(sla);
            probe.Created(created);
            probe.Agent(assignee);
            probe.Status(statusId);
            probe.Channel(channel);
            return probe;
        }

        private void Created(DateTime value) => CreationTime = value;

        private void Agent(Guid? id) => AssignedAgentId = id;

        private void Status(Guid id) => WorkflowStatusId = id;

        private void Channel(TicketChannelOrigin value) => ChannelOrigin = value;
    }
}
