using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.MongoDB.Search;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

public class MongoTicketJqlPlanningFieldTests
{
    private static readonly Guid StoryType = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1");
    private static readonly Guid Epic = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb1");
    private static readonly Guid Story = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb2");
    private static readonly Guid Subtask = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb3");
    private static readonly Guid SprintOpen = Guid.Parse("cccccccc-cccc-cccc-cccc-ccccccccccc1");
    private static readonly Guid SprintClosed = Guid.Parse("cccccccc-cccc-cccc-cccc-ccccccccccc2");

    [Theory]
    [InlineData("issueType = Story", "IssueTypeId", "")]
    [InlineData("issueType != Story", "IssueTypeId", "$")]
    [InlineData("issueType IN (Story, Bug)", "IssueTypeId", "$in")]
    [InlineData("issueType NOT IN (Story)", "IssueTypeId", "$")]
    [InlineData("issueType IS EMPTY", "IssueTypeId", "null")]
    [InlineData("issueType IS NOT EMPTY", "IssueTypeId", "$")]
    [InlineData("parent = \"bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb1\"", "ParentTicketId", "")]
    [InlineData("parent != \"bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb1\"", "ParentTicketId", "$")]
    [InlineData("parent IN (\"bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb1\")", "ParentTicketId", "$in")]
    [InlineData("parent NOT IN (\"bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb1\")", "ParentTicketId", "$")]
    [InlineData("parent IS EMPTY", "ParentTicketId", "null")]
    [InlineData("parent IS NOT EMPTY", "ParentTicketId", "$")]
    [InlineData("epic = \"bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb1\"", "ParentTicketId", "")]
    [InlineData("epic != \"bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb1\"", "ParentTicketId", "$")]
    [InlineData("epic IN (\"bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb1\")", "ParentTicketId", "$in")]
    [InlineData("epic NOT IN (\"bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb1\")", "ParentTicketId", "$")]
    [InlineData("epic IS EMPTY", "ParentTicketId", "null")]
    [InlineData("epic IS NOT EMPTY", "ParentTicketId", "$")]
    [InlineData("due = \"2026-05-01\"", "DueDate", "")]
    [InlineData("due != \"2026-05-01\"", "DueDate", "$")]
    [InlineData("due > \"2026-05-01\"", "DueDate", "$gt")]
    [InlineData("due >= \"2026-05-01\"", "DueDate", "$gte")]
    [InlineData("due < \"2026-05-01\"", "DueDate", "$lt")]
    [InlineData("due <= \"2026-05-01\"", "DueDate", "$lte")]
    [InlineData("due IN (\"2026-05-01\", \"2026-06-01\")", "DueDate", "$in")]
    [InlineData("due NOT IN (\"2026-05-01\")", "DueDate", "$")]
    [InlineData("due IS EMPTY", "DueDate", "null")]
    [InlineData("due IS NOT EMPTY", "DueDate", "$")]
    [InlineData("sprint = Alpha", "SprintId", "")]
    [InlineData("sprint != Alpha", "SprintId", "$")]
    [InlineData("sprint IN (Alpha, Beta)", "SprintId", "$in")]
    [InlineData("sprint NOT IN (Alpha)", "SprintId", "$")]
    [InlineData("sprint IS EMPTY", "SprintId", "null")]
    [InlineData("sprint IS NOT EMPTY", "SprintId", "$")]
    [InlineData("sprint = openSprints()", "SprintId", "$in")]
    [InlineData("sprint = closedSprints()", "SprintId", "")]
    [InlineData("storyPoints = 5", "StoryPoints", "")]
    [InlineData("storyPoints != 5", "StoryPoints", "$")]
    [InlineData("storyPoints > 1", "StoryPoints", "$gt")]
    [InlineData("storyPoints >= 1", "StoryPoints", "$gte")]
    [InlineData("storyPoints < 5", "StoryPoints", "$lt")]
    [InlineData("storyPoints <= 1", "StoryPoints", "$lte")]
    [InlineData("storyPoints IN (1, 5)", "StoryPoints", "$in")]
    [InlineData("storyPoints NOT IN (5)", "StoryPoints", "$")]
    [InlineData("storyPoints IS EMPTY", "StoryPoints", "null")]
    [InlineData("storyPoints IS NOT EMPTY", "StoryPoints", "$")]
    [InlineData("originalEstimate = 2h", "OriginalEstimateMinutes", "120")]
    [InlineData("originalEstimate != 1h", "OriginalEstimateMinutes", "$")]
    [InlineData("originalEstimate > 1h", "OriginalEstimateMinutes", "$gt")]
    [InlineData("originalEstimate >= 1h", "OriginalEstimateMinutes", "$gte")]
    [InlineData("originalEstimate < 2h", "OriginalEstimateMinutes", "$lt")]
    [InlineData("originalEstimate <= 1h", "OriginalEstimateMinutes", "$lte")]
    [InlineData("originalEstimate IN (1h, 2h)", "OriginalEstimateMinutes", "$in")]
    [InlineData("originalEstimate NOT IN (2h)", "OriginalEstimateMinutes", "$")]
    [InlineData("originalEstimate IS EMPTY", "OriginalEstimateMinutes", "null")]
    [InlineData("originalEstimate IS NOT EMPTY", "OriginalEstimateMinutes", "$")]
    [InlineData("remaining = 30m", "RemainingEstimateMinutes", "30")]
    [InlineData("remaining != 30m", "RemainingEstimateMinutes", "$")]
    [InlineData("remaining > 0", "RemainingEstimateMinutes", "$gt")]
    [InlineData("remaining >= 0", "RemainingEstimateMinutes", "$gte")]
    [InlineData("remaining < 1h", "RemainingEstimateMinutes", "$lt")]
    [InlineData("remaining <= 1h", "RemainingEstimateMinutes", "$lte")]
    [InlineData("remaining IN (0, 30)", "RemainingEstimateMinutes", "$in")]
    [InlineData("remaining NOT IN (30)", "RemainingEstimateMinutes", "$")]
    [InlineData("remaining IS EMPTY", "RemainingEstimateMinutes", "null")]
    [InlineData("remaining IS NOT EMPTY", "RemainingEstimateMinutes", "$")]
    [InlineData("timeSpent = 45", "TimeSpentMinutes", "45")]
    [InlineData("timeSpent != 45", "TimeSpentMinutes", "$")]
    [InlineData("timeSpent > 1h", "TimeSpentMinutes", "$gt")]
    [InlineData("timeSpent >= 30m", "TimeSpentMinutes", "$gte")]
    [InlineData("timeSpent < 30", "TimeSpentMinutes", "$lt")]
    [InlineData("timeSpent <= 30", "TimeSpentMinutes", "$lte")]
    [InlineData("timeSpent IN (30, 90)", "TimeSpentMinutes", "$in")]
    [InlineData("timeSpent NOT IN (30)", "TimeSpentMinutes", "$")]
    [InlineData("timeSpent IS EMPTY", "TimeSpentMinutes", "0")]
    [InlineData("timeSpent IS NOT EMPTY", "TimeSpentMinutes", "$")]
    [InlineData("labels = bug", "LabelNames", "BUG")]
    [InlineData("labels != bug", "LabelNames", "$")]
    [InlineData("labels ~ \"fea\"", "LabelNames", "FEA")]
    [InlineData("labels IN (bug, feature)", "LabelNames", "BUG")]
    [InlineData("labels NOT IN (feature)", "LabelNames", "$")]
    [InlineData("labels IS EMPTY", "LabelNames", "null")]
    [InlineData("labels IS NOT EMPTY", "LabelNames", "$")]
    public async Task Each_operator_targets_the_ticket_field(string query, string field, string marker)
    {
        var document = await RenderAsync(query);
        document.ToString().ShouldContain(field);
        if (marker.Length > 0)
        {
            document.ToString().ShouldContain(marker);
        }
    }

    [Fact]
    public async Task Open_sprints_filter_uses_the_sprint_id_set()
    {
        var document = await RenderAsync("sprint = openSprints()");
        document.ToString().ShouldContain("SprintId");
        document.ToString().ShouldContain("$in");
    }

    [Fact]
    public async Task Epic_chain_becomes_an_id_set()
    {
        var compiled = await TicketJqlCompiler.CompileAsync(
            "epic = \"" + Epic + "\"",
            new TicketJqlBindContext
            {
                ParentTicketIdByTicketId = new Dictionary<Guid, Guid?>
                {
                    [Epic] = null,
                    [Story] = Epic,
                    [Subtask] = Story
                }
            },
            customFields: null);
        compiled.Success.ShouldBeTrue();
        var document = Render(MongoTicketJqlTranslator.Translate(compiled.Filter));
        document.Names.ShouldContain("_id");
        document["_id"]["$in"].AsBsonArray.Count.ShouldBe(2);
    }

    [Fact]
    public async Task Order_by_due_date_sorts_that_field()
    {
        var compiled = await CompileAsync("ORDER BY due DESC, storyPoints ASC");
        var sort = Render(MongoTicketJqlTranslator.TranslateSort(compiled.Order));
        sort.GetElement(0).Name.ShouldBe("DueDate");
        sort["DueDate"].ToInt32().ShouldBe(-1);
        sort.GetElement(1).Name.ShouldBe("StoryPoints");
        sort["StoryPoints"].ToInt32().ShouldBe(1);
    }

    [Theory]
    [InlineData("issueLinkType = blocks", 1, false)]
    [InlineData("issueLinkType = \"is blocked by\"", 1, false)]
    [InlineData("issueLinkType IN (blocks, \"is blocked by\")", 2, false)]
    [InlineData("issueLinkType != blocks", 1, true)]
    [InlineData("issueLinkType NOT IN (\"is blocked by\")", 1, true)]
    [InlineData("issueLinkType IS EMPTY", 2, true)]
    [InlineData("issueLinkType IS NOT EMPTY", 2, false)]
    [InlineData("linkType = relates", 0, false)]
    [InlineData("linkedTicket = HD-T", 1, false)]
    [InlineData("linkedIssue = HD-S", 1, false)]
    [InlineData("linkedTicket != HD-S", 1, true)]
    [InlineData("linkedTicket IS EMPTY", 2, true)]
    [InlineData("linkedTicket IS NOT EMPTY", 2, false)]
    public async Task Issue_link_type_becomes_an_id_set(string query, int count, bool negated)
    {
        var document = Render(MongoTicketJqlTranslator.Translate((await CompileLinksAsync(query)).Filter));
        var text = document.ToString();
        if (count == 0)
        {
            text.ShouldContain("$in");
            return;
        }

        document.Names.ShouldContain("_id");
        var clause = document["_id"].AsBsonDocument;
        var set = clause[negated ? "$nin" : "$in"].AsBsonArray;
        set.Count.ShouldBe(count);
    }

    [Fact]
    public async Task Label_equality_keeps_the_separator_so_bug_is_not_bugfix()
    {
        var document = await RenderAsync("labels = bug");
        var pattern = document["LabelNames"].AsBsonRegularExpression.Pattern;
        pattern.ShouldContain("BUG");
        pattern.ShouldNotBe("BUG");
    }

    private static async Task<BsonDocument> RenderAsync(string query)
    {
        var compiled = await CompileAsync(query);
        compiled.Success.ShouldBeTrue(query + " " + string.Join(",", compiled.Errors.Select(error => error.Code)));
        return Render(MongoTicketJqlTranslator.Translate(compiled.Filter));
    }

    private static Task<TicketJqlCompilation> CompileLinksAsync(string query)
    {
        var source = Guid.Parse("33333333-3333-3333-3333-333333333111");
        var target = Guid.Parse("33333333-3333-3333-3333-333333333222");
        var blocks = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var relates = Guid.Parse("22222222-2222-2222-2222-222222222222");
        return TicketJqlCompiler.CompileAsync(query, new TicketJqlBindContext
        {
            IssueLinkTypes =
            [
                new TicketJqlIssueLinkTypeName(blocks, "blocks", "blocks", "is blocked by", false),
                new TicketJqlIssueLinkTypeName(relates, "relates", "relates to", "relates to", true)
            ],
            IssueLinkEdges = [new TicketJqlIssueLinkEdge(blocks, source, target)],
            TicketIdsByNumber = new Dictionary<string, IReadOnlyList<Guid>>(StringComparer.OrdinalIgnoreCase)
            {
                ["HD-S"] = [source],
                ["HD-T"] = [target]
            }
        }, customFields: null);
    }

    private static Task<TicketJqlCompilation> CompileAsync(string query) =>
        TicketJqlCompiler.CompileAsync(query, new TicketJqlBindContext
        {
            UtcNow = new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc),
            IssueTypeIdsByName = new Dictionary<string, IReadOnlyList<Guid>>(StringComparer.OrdinalIgnoreCase)
            {
                ["Story"] = [StoryType],
                ["Bug"] = [Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa2")]
            },
            SprintIdsByName = new Dictionary<string, IReadOnlyList<Guid>>(StringComparer.OrdinalIgnoreCase)
            {
                ["Alpha"] = [SprintOpen],
                ["Beta"] = [SprintClosed]
            },
            OpenSprintIds = [SprintOpen, SprintClosed],
            ClosedSprintIds = [SprintClosed]
        }, customFields: null);

    private static BsonDocument Render(FilterDefinition<Ticket> filter)
    {
        var serializer = BsonSerializer.LookupSerializer<Ticket>();
        return filter.Render(new RenderArgs<Ticket>(serializer, BsonSerializer.SerializerRegistry));
    }

    private static BsonDocument Render(SortDefinition<Ticket> sort)
    {
        var serializer = BsonSerializer.LookupSerializer<Ticket>();
        return sort.Render(new RenderArgs<Ticket>(serializer, BsonSerializer.SerializerRegistry));
    }
}
