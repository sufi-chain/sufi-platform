using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore.Search;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

public class EfCoreTicketJqlPlanningFieldTests
{
    private static readonly Guid StoryType = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1");
    private static readonly Guid BugType = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa2");
    private static readonly Guid Epic = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb1");
    private static readonly Guid Story = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb2");
    private static readonly Guid SprintOpen = Guid.Parse("cccccccc-cccc-cccc-cccc-ccccccccccc1");
    private static readonly Guid SprintClosed = Guid.Parse("cccccccc-cccc-cccc-cccc-ccccccccccc2");

    private readonly List<Probe> _tickets;

    public EfCoreTicketJqlPlanningFieldTests()
    {
        var workflow = new TicketWorkflow(Guid.NewGuid(), null, TicketWorkflow.DefaultName, null, true);
        workflow.AddStatus(new TicketWorkflowStatus(Guid.NewGuid(), null, workflow.Id, "open", 0, "#111111", true, false, false, false, false, true, null));
        _tickets =
        [
            Probe.Create(workflow, "HD-1", StoryType, Epic, new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc), SprintOpen, 5m, 120, 60, 30, ["bug"]),
            Probe.Create(workflow, "HD-2", null, null, null, null, null, null, null, 0, null),
            Probe.Create(workflow, "HD-3", BugType, Story, new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc), SprintClosed, 1m, 60, 0, 90, ["feature", "bug"])
        ];
    }

    [Theory]
    [InlineData("issueType = Story", "HD-1")]
    [InlineData("issueType != Story", "HD-2,HD-3")]
    [InlineData("issueType IN (Story, Bug)", "HD-1,HD-3")]
    [InlineData("issueType NOT IN (Story)", "HD-2,HD-3")]
    [InlineData("issueType IS EMPTY", "HD-2")]
    [InlineData("issueType IS NOT EMPTY", "HD-1,HD-3")]
    [InlineData("type = Bug", "HD-3")]
    [InlineData("parent = \"bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb1\"", "HD-1")]
    [InlineData("parent != \"bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb1\"", "HD-2,HD-3")]
    [InlineData("parent IN (\"bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb1\", \"bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb2\")", "HD-1,HD-3")]
    [InlineData("parent NOT IN (\"bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb1\")", "HD-2,HD-3")]
    [InlineData("parent IS EMPTY", "HD-2")]
    [InlineData("parent IS NOT EMPTY", "HD-1,HD-3")]
    [InlineData("epic = \"bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb1\"", "HD-1")]
    [InlineData("epic != \"bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb1\"", "HD-2,HD-3")]
    [InlineData("epic IS EMPTY", "HD-2")]
    [InlineData("epic IS NOT EMPTY", "HD-1,HD-3")]
    [InlineData("due = \"2026-05-01\"", "HD-1")]
    [InlineData("due != \"2026-05-01\"", "HD-2,HD-3")]
    [InlineData("due > \"2026-05-15\"", "HD-3")]
    [InlineData("due >= \"2026-05-01\"", "HD-1,HD-3")]
    [InlineData("due < \"2026-06-01\"", "HD-1")]
    [InlineData("due <= \"2026-05-01\"", "HD-1")]
    [InlineData("due IN (\"2026-05-01\", \"2026-06-01\")", "HD-1,HD-3")]
    [InlineData("due NOT IN (\"2026-05-01\")", "HD-2,HD-3")]
    [InlineData("due IS EMPTY", "HD-2")]
    [InlineData("due IS NOT EMPTY", "HD-1,HD-3")]
    [InlineData("dueDate < now()", "HD-1,HD-3")]
    [InlineData("sprint = openSprints()", "HD-1")]
    [InlineData("sprint = closedSprints()", "HD-3")]
    [InlineData("sprint = Alpha", "HD-1")]
    [InlineData("sprint != \"cccccccc-cccc-cccc-cccc-ccccccccccc1\"", "HD-2,HD-3")]
    [InlineData("sprint IN (Alpha, Beta)", "HD-1,HD-3")]
    [InlineData("sprint NOT IN (Alpha)", "HD-2,HD-3")]
    [InlineData("sprint IS EMPTY", "HD-2")]
    [InlineData("sprint IS NOT EMPTY", "HD-1,HD-3")]
    [InlineData("storyPoints = 5", "HD-1")]
    [InlineData("storyPoints != 5", "HD-2,HD-3")]
    [InlineData("storyPoints > 1", "HD-1")]
    [InlineData("storyPoints >= 1", "HD-1,HD-3")]
    [InlineData("storyPoints < 5", "HD-3")]
    [InlineData("storyPoints <= 1", "HD-3")]
    [InlineData("storyPoints IN (1, 8)", "HD-3")]
    [InlineData("storyPoints NOT IN (5)", "HD-2,HD-3")]
    [InlineData("storyPoints IS EMPTY", "HD-2")]
    [InlineData("storyPoints IS NOT EMPTY", "HD-1,HD-3")]
    [InlineData("points = 1", "HD-3")]
    [InlineData("originalEstimate = 2h", "HD-1")]
    [InlineData("originalEstimate != 2h", "HD-2,HD-3")]
    [InlineData("originalEstimate > 1h", "HD-1")]
    [InlineData("originalEstimate >= 1h", "HD-1,HD-3")]
    [InlineData("originalEstimate < 2h", "HD-3")]
    [InlineData("originalEstimate <= 1h", "HD-3")]
    [InlineData("originalEstimate IN (1h, 2h)", "HD-1,HD-3")]
    [InlineData("originalEstimate NOT IN (2h)", "HD-2,HD-3")]
    [InlineData("originalEstimate IS EMPTY", "HD-2")]
    [InlineData("originalEstimate IS NOT EMPTY", "HD-1,HD-3")]
    [InlineData("remaining = 1h", "HD-1")]
    [InlineData("remaining = 0", "HD-3")]
    [InlineData("remaining != 0", "HD-1,HD-2")]
    [InlineData("remaining > 0", "HD-1")]
    [InlineData("remaining >= 0", "HD-1,HD-3")]
    [InlineData("remaining < 1h", "HD-3")]
    [InlineData("remaining <= 0", "HD-3")]
    [InlineData("remaining IN (0, 60)", "HD-1,HD-3")]
    [InlineData("remaining NOT IN (60)", "HD-2,HD-3")]
    [InlineData("remaining IS EMPTY", "HD-2")]
    [InlineData("remaining IS NOT EMPTY", "HD-1,HD-3")]
    [InlineData("timeSpent = 30", "HD-1")]
    [InlineData("timeSpent != 30", "HD-2,HD-3")]
    [InlineData("timeSpent > 1h", "HD-3")]
    [InlineData("timeSpent >= 30m", "HD-1,HD-3")]
    [InlineData("timeSpent < 30", "HD-2")]
    [InlineData("timeSpent <= 30", "HD-1,HD-2")]
    [InlineData("timeSpent IN (30, 90)", "HD-1,HD-3")]
    [InlineData("timeSpent NOT IN (30)", "HD-2,HD-3")]
    [InlineData("timeSpent IS EMPTY", "HD-2")]
    [InlineData("timeSpent IS NOT EMPTY", "HD-1,HD-3")]
    [InlineData("labels = bug", "HD-1,HD-3")]
    [InlineData("labels = BUG", "HD-1,HD-3")]
    [InlineData("labels = debug", "")]
    [InlineData("labels != bug", "HD-2")]
    [InlineData("labels ~ \"fea\"", "HD-3")]
    [InlineData("labels IN (bug, missing)", "HD-1,HD-3")]
    [InlineData("labels NOT IN (feature)", "HD-1,HD-2")]
    [InlineData("labels IS EMPTY", "HD-2")]
    [InlineData("labels IS NOT EMPTY", "HD-1,HD-3")]
    [InlineData("label = feature", "HD-3")]
    [InlineData("issueLinkType = blocks", "HD-1")]
    [InlineData("issueLinkType = \"is blocked by\"", "HD-3")]
    [InlineData("linkType = blocks", "HD-1")]
    [InlineData("issueLinkType IN (blocks, \"is blocked by\")", "HD-1,HD-3")]
    [InlineData("issueLinkType NOT IN (blocks)", "HD-2,HD-3")]
    [InlineData("issueLinkType != \"is blocked by\"", "HD-1,HD-2")]
    [InlineData("issueLinkType = relates", "")]
    [InlineData("issueLinkType IS EMPTY", "HD-2")]
    [InlineData("issueLinkType IS NOT EMPTY", "HD-1,HD-3")]
    [InlineData("linkedTicket = HD-3", "HD-1")]
    [InlineData("linkedTicket = HD-1", "HD-3")]
    [InlineData("linkedIssue = HD-3", "HD-1")]
    [InlineData("linkedTicket != HD-1", "HD-1,HD-2")]
    [InlineData("linkedTicket IN (HD-1, HD-3)", "HD-1,HD-3")]
    [InlineData("linkedTicket NOT IN (HD-3)", "HD-2,HD-3")]
    [InlineData("linkedTicket IS EMPTY", "HD-2")]
    [InlineData("linkedTicket IS NOT EMPTY", "HD-1,HD-3")]
    [InlineData("issueLinkType = blocks AND linkedTicket = HD-3", "HD-1")]
    [InlineData("issueLinkType = \"is blocked by\" AND linkedTicket = HD-1", "HD-3")]
    public async Task Each_operator_matches_the_planning_fields(string query, string expected)
    {
        var numbers = await MatchAsync(query);
        numbers.ShouldBe(Split(expected));
    }

    [Fact]
    public async Task Epic_membership_includes_subtasks_when_the_parent_chain_is_known()
    {
        var storyTicket = _tickets[0];
        var subtask = _tickets[2];
        var compiled = await TicketJqlCompiler.CompileAsync(
            "epic = \"" + Epic + "\"",
            new TicketJqlBindContext
            {
                ParentTicketIdByTicketId = new Dictionary<Guid, Guid?>
                {
                    [Epic] = null,
                    [storyTicket.Id] = Epic,
                    [Story] = Epic,
                    [subtask.Id] = Story
                }
            },
            customFields: null);
        compiled.Success.ShouldBeTrue(string.Join(",", compiled.Errors.Select(error => error.Code)));
        var predicate = EfCoreTicketJqlTranslator.Translate(compiled.Filter).Compile();
        _tickets.Where(predicate).Select(ticket => ticket.Number).OrderBy(number => number).ShouldBe(["HD-1", "HD-3"]);
    }

    [Fact]
    public async Task Order_by_story_points_puts_the_highest_first()
    {
        var compiled = await CompileAsync("ORDER BY storyPoints DESC");
        TicketJqlOrdering.Apply(_tickets.AsQueryable(), compiled.Order).Select(ticket => ticket.Number).ShouldBe(["HD-1", "HD-3", "HD-2"]);
    }

    private async Task<List<string>> MatchAsync(string query)
    {
        var compiled = await CompileAsync(query);
        compiled.Success.ShouldBeTrue(query + " " + string.Join(",", compiled.Errors.Select(error => error.Code)));
        var predicate = EfCoreTicketJqlTranslator.Translate(compiled.Filter).Compile();
        return _tickets.Where(predicate).Select(ticket => ticket.Number).OrderBy(number => number).ToList();
    }

    [Fact]
    public async Task Symmetric_link_type_matches_both_ends()
    {
        var compiled = await TicketJqlCompiler.CompileAsync(
            "issueLinkType = \"relates to\"",
            new TicketJqlBindContext
            {
                IssueLinkTypes = [new TicketJqlIssueLinkTypeName(RelatesType, "relates", "relates to", "relates to", true)],
                IssueLinkEdges = [new TicketJqlIssueLinkEdge(RelatesType, _tickets[0].Id, _tickets[1].Id)]
            },
            customFields: null);
        compiled.Success.ShouldBeTrue();
        var predicate = EfCoreTicketJqlTranslator.Translate(compiled.Filter).Compile();
        _tickets.Where(predicate).Select(ticket => ticket.Number).OrderBy(number => number).ShouldBe(["HD-1", "HD-2"]);
    }

    private Task<TicketJqlCompilation> CompileAsync(string query) =>
        TicketJqlCompiler.CompileAsync(query, Context(), customFields: null);

    private TicketJqlBindContext Context() => new()
    {
        UtcNow = new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc),
        IssueTypeIdsByName = new Dictionary<string, IReadOnlyList<Guid>>(StringComparer.OrdinalIgnoreCase)
        {
            ["Story"] = [StoryType],
            ["Bug"] = [BugType]
        },
        SprintIdsByName = new Dictionary<string, IReadOnlyList<Guid>>(StringComparer.OrdinalIgnoreCase)
        {
            ["Alpha"] = [SprintOpen],
            ["Beta"] = [SprintClosed]
        },
        OpenSprintIds = [SprintOpen],
        ClosedSprintIds = [SprintClosed],
        IssueLinkTypes =
        [
            new TicketJqlIssueLinkTypeName(BlocksType, "blocks", "blocks", "is blocked by", false),
            new TicketJqlIssueLinkTypeName(RelatesType, "relates", "relates to", "relates to", true)
        ],
        IssueLinkEdges = [new TicketJqlIssueLinkEdge(BlocksType, _tickets[0].Id, _tickets[2].Id)],
        TicketIdsByNumber = new Dictionary<string, IReadOnlyList<Guid>>(StringComparer.OrdinalIgnoreCase)
        {
            ["HD-1"] = [_tickets[0].Id],
            ["HD-2"] = [_tickets[1].Id],
            ["HD-3"] = [_tickets[2].Id]
        }
    };

    private static readonly Guid BlocksType = Guid.Parse("dddddddd-dddd-dddd-dddd-ddddddddddd1");
    private static readonly Guid RelatesType = Guid.Parse("dddddddd-dddd-dddd-dddd-ddddddddddd2");

    private static List<string> Split(string expected) =>
        string.IsNullOrEmpty(expected) ? [] : expected.Split(',').OrderBy(number => number).ToList();

    private sealed class Probe : Ticket
    {
        private Probe(Guid id, string number, TicketWorkflow workflow)
            : base(id, number, number, number, TicketPriority.Normal, null, null, null, workflow)
        {
        }

        public static Probe Create(
            TicketWorkflow workflow,
            string number,
            Guid? issueTypeId,
            Guid? parentId,
            DateTime? due,
            Guid? sprintId,
            decimal? points,
            int? original,
            int? remaining,
            int spent,
            IEnumerable<string>? labels)
        {
            var probe = new Probe(Guid.NewGuid(), number, workflow);
            probe.IssueTypeId = issueTypeId;
            probe.ParentTicketId = parentId;
            probe.DueDate = due;
            probe.SprintId = sprintId;
            probe.StoryPoints = points;
            probe.OriginalEstimateMinutes = original;
            probe.RemainingEstimateMinutes = remaining;
            probe.TimeSpentMinutes = spent;
            probe.SetLabelNames(labels);
            return probe;
        }
    }
}
