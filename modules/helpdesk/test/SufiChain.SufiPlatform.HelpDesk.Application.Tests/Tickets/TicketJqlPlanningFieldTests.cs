using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

public class TicketJqlPlanningFieldTests
{
    private static readonly Guid Story = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid Subtask = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid Epic = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid OpenSprint = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid ClosedSprint = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");

    [Theory]
    [InlineData("issueType", "type")]
    [InlineData("issueType", "issuetype")]
    [InlineData("parent", "parentTicket")]
    [InlineData("epic", "epicLink")]
    [InlineData("labels", "label")]
    [InlineData("due", "dueDate")]
    [InlineData("storyPoints", "points")]
    [InlineData("originalEstimate", "timeoriginalestimate")]
    [InlineData("remaining", "timeestimate")]
    [InlineData("timeSpent", "timespent")]
    public void Catalog_accepts_the_jira_name(string canonical, string alias)
    {
        TicketJqlFieldCatalog.Find(alias)!.Name.ShouldBe(canonical);
    }

    [Theory]
    [InlineData("90", 90)]
    [InlineData("1h", 60)]
    [InlineData("1h30m", 90)]
    [InlineData("1.5h", 90)]
    [InlineData("1d", 480)]
    [InlineData("1w", 2400)]
    [InlineData("1w2d", 3360)]
    public void Durations_use_minutes_and_an_eight_hour_day(string text, int minutes)
    {
        TicketJqlDurations.TryMinutes(text, out var parsed).ShouldBeTrue();
        parsed.ShouldBe(minutes);
    }

    [Fact]
    public void Labels_do_not_let_a_shorter_name_match_a_longer_one()
    {
        var packed = TicketJqlLabels.Pack(["bug", "bugfix"]);
        packed!.Contains(TicketJqlLabels.Needle("bug", substring: false)).ShouldBeTrue();
        packed.Contains(TicketJqlLabels.Needle("bugfix", substring: false)).ShouldBeTrue();
        TicketJqlLabels.Pack(["bugfix"])!.Contains(TicketJqlLabels.Needle("bug", substring: false)).ShouldBeFalse();
    }

    [Fact]
    public void Epic_members_include_stories_and_subtasks()
    {
        var parents = new Dictionary<Guid, Guid?>
        {
            [Epic] = null,
            [Story] = Epic,
            [Subtask] = Story
        };
        var members = TicketJqlEpics.Members([Epic], parents);
        members.OrderBy(id => id).ShouldBe(new[] { Story, Subtask }.OrderBy(id => id));
        members.ShouldNotContain(Epic);
    }

    [Fact]
    public void Binder_resolves_issue_type_sprint_parent_and_durations()
    {
        var bound = Bind("issueType = Story AND sprint = Alpha AND parent = \"HD-9\" AND originalEstimate >= 1h30m AND storyPoints = 1.5");
        var and = bound.Filter.ShouldBeOfType<TicketJqlAndNode>();
        and.Terms[0].ShouldBeOfType<TicketJqlCompareNode>().Values[0].Guid.ShouldBe(Story);
        and.Terms[1].ShouldBeOfType<TicketJqlCompareNode>().Values[0].Guid.ShouldBe(OpenSprint);
        and.Terms[2].ShouldBeOfType<TicketJqlCompareNode>().Values[0].Guid.ShouldBe(Subtask);
        and.Terms[3].ShouldBeOfType<TicketJqlCompareNode>().Values[0].Number.ShouldBe(90);
        and.Terms[4].ShouldBeOfType<TicketJqlCompareNode>().Values[0].Number.ShouldBe(1.5m);
    }

    [Fact]
    public void Open_sprints_become_an_in_list_and_an_empty_list_matches_nothing()
    {
        var open = Bind("sprint = openSprints()", openSprints: [OpenSprint, ClosedSprint]).Filter.ShouldBeOfType<TicketJqlCompareNode>();
        open.Operator.ShouldBe(TicketJqlOperator.In);
        open.Values.Select(value => value.Guid).ShouldBe([OpenSprint, ClosedSprint]);

        var none = Bind("sprint = openSprints()", openSprints: []).Filter.ShouldBeOfType<TicketJqlConstantNode>();
        none.Value.ShouldBeFalse();
        Bind("sprint != closedSprints()", closedSprints: []).Filter.ShouldBeOfType<TicketJqlConstantNode>().Value.ShouldBeTrue();
    }

    [Fact]
    public void Sprint_functions_are_rejected_on_other_fields()
    {
        var bound = Bind("due = openSprints()");
        bound.Success.ShouldBeFalse();
        bound.Errors[0].Code.ShouldBe(TicketJqlCodes.TypeMismatch);
    }

    [Fact]
    public void Epic_query_uses_the_parent_chain_when_the_map_is_present()
    {
        var bound = Bind("epic = \"" + Epic + "\"");
        var compare = bound.Filter.ShouldBeOfType<TicketJqlCompareNode>();
        compare.Field.Canonical.ShouldBe("id");
        compare.Operator.ShouldBe(TicketJqlOperator.In);
        compare.Values.Select(value => value.Guid!.Value).OrderBy(id => id).ShouldBe(new[] { Story, Subtask }.OrderBy(id => id));
    }

    [Fact]
    public void Epic_without_a_parent_map_stays_on_the_parent_column()
    {
        var bound = TicketJqlBinder.Bind(TicketJqlParser.Parse("epic = \"" + Epic + "\""), new TicketJqlBindContext());
        var compare = bound.Filter.ShouldBeOfType<TicketJqlCompareNode>();
        compare.Field.Canonical.ShouldBe("epic");
        compare.Values[0].Guid.ShouldBe(Epic);
    }

    [Fact]
    public void Suggestions_offer_the_new_fields_functions_and_names()
    {
        Inserts(TicketJqlSuggester.Suggest("issue", 5)).ShouldContain("issueType ");
        Inserts(TicketJqlSuggester.Suggest("storyPoints ", 12)).ShouldContain("> ");
        Inserts(TicketJqlSuggester.Suggest("storyPoints ", 12)).ShouldNotContain("~ ");
        Inserts(TicketJqlSuggester.Suggest("due >= ", 7)).ShouldContain("now() ");
        Inserts(TicketJqlSuggester.Suggest("sprint = ", 9, sprintNames: ["Alpha"])).ShouldContain("openSprints() ");
        Inserts(TicketJqlSuggester.Suggest("sprint = ", 9, sprintNames: ["Alpha"])).ShouldContain("closedSprints() ");
        Inserts(TicketJqlSuggester.Suggest("sprint = ", 9, sprintNames: ["Alpha"])).ShouldContain("Alpha ");
        Inserts(TicketJqlSuggester.Suggest("issueType = ", 12, issueTypeNames: ["Story"])).ShouldContain("Story ");
        Inserts(TicketJqlSuggester.Suggest("labels ", 7)).ShouldContain("~ ");
        Inserts(TicketJqlSuggester.Suggest("issueL", 6)).ShouldContain("issueLinkType ");
        Inserts(TicketJqlSuggester.Suggest("linked", 6)).ShouldContain("linkedTicket ");
        Inserts(TicketJqlSuggester.Suggest("issueLinkType = ", 16, linkTypeNames: ["blocks", "is blocked by"]))
            .ShouldContain("blocks ");
        Inserts(TicketJqlSuggester.Suggest("issueLinkType = is", 18, linkTypeNames: ["blocks", "is blocked by"]))
            .ShouldContain("\"is blocked by\" ");
    }

    [Theory]
    [InlineData("issueLinkType = blocks", "source")]
    [InlineData("issueLinkType = BLOCKS", "source")]
    [InlineData("linkType = \"is blocked by\"", "target")]
    [InlineData("issueLinkType = relates", "both")]
    [InlineData("issueLinkType = \"relates to\"", "both")]
    [InlineData("issueLinkType IN (blocks, \"is blocked by\")", "either")]
    [InlineData("issueLinkType != blocks", "not-source")]
    [InlineData("issueLinkType NOT IN (\"is blocked by\")", "not-target")]
    [InlineData("issueLinkType IS EMPTY", "none")]
    [InlineData("issueLinkType IS NOT EMPTY", "any")]
    public void Issue_link_type_selects_the_matching_end(string query, string expected)
    {
        var bound = Bind(query);
        bound.Success.ShouldBeTrue(string.Join(",", bound.Errors.Select(error => error.Code)));
        Ids(bound).OrderBy(id => id).ShouldBe(Expected(expected).OrderBy(id => id));
    }

    [Theory]
    [InlineData("linkedTicket = HD-T", "source")]
    [InlineData("linkedIssue = HD-S", "partners")]
    [InlineData("linkedTicket = HD-O", "source")]
    [InlineData("linkedTicket IN (HD-T, HD-O)", "source")]
    [InlineData("linkedTicket != HD-T", "not-source")]
    [InlineData("linkedTicket NOT IN (HD-S)", "not-partners")]
    [InlineData("linkedTicket IS EMPTY", "none")]
    [InlineData("linkedTicket IS NOT EMPTY", "any")]
    [InlineData("linkedTicket = HD-9", "empty")]
    public void Linked_ticket_selects_the_other_end(string query, string expected)
    {
        var bound = Bind(query);
        bound.Success.ShouldBeTrue(string.Join(",", bound.Errors.Select(error => error.Code)));
        Ids(bound).OrderBy(id => id).ShouldBe(Expected(expected).OrderBy(id => id));
    }

    [Fact]
    public void Link_type_and_linked_ticket_keep_one_end()
    {
        var outward = Bind("issueLinkType = blocks AND linkedTicket = HD-T");
        outward.Success.ShouldBeTrue();
        Ends(outward).ShouldBe(new[] { Source });

        var inward = Bind("issueLinkType = \"is blocked by\" AND linkedTicket = HD-S");
        inward.Success.ShouldBeTrue();
        Ends(inward).ShouldBe(new[] { Target });
    }

    [Fact]
    public void Unknown_linked_ticket_is_rejected()
    {
        var bound = Bind("linkedTicket = HD-missing");
        bound.Success.ShouldBeFalse();
        bound.Errors[0].Code.ShouldBe(TicketJqlCodes.InvalidGuid);
    }

    [Fact]
    public void Unknown_issue_link_type_is_rejected()
    {
        var bound = Bind("issueLinkType = nope");
        bound.Success.ShouldBeFalse();
        bound.Errors[0].Code.ShouldBe(TicketJqlCodes.UnknownValue);
    }

    [Fact]
    public void Story_points_reject_a_text_operator()
    {
        var bound = Bind("storyPoints ~ 1");
        bound.Success.ShouldBeFalse();
        bound.Errors[0].Code.ShouldBe(TicketJqlCodes.TypeMismatch);
    }

    private static TicketJqlParseResult Bind(
        string query,
        IReadOnlyCollection<Guid>? openSprints = null,
        IReadOnlyCollection<Guid>? closedSprints = null) =>
        TicketJqlBinder.Bind(TicketJqlParser.Parse(query), Context(openSprints, closedSprints));

    private static TicketJqlBindContext Context(
        IReadOnlyCollection<Guid>? openSprints,
        IReadOnlyCollection<Guid>? closedSprints) => new()
    {
        UtcNow = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc),
        IssueTypeIdsByName = new Dictionary<string, IReadOnlyList<Guid>>(StringComparer.OrdinalIgnoreCase)
        {
            ["Story"] = [Story]
        },
        SprintIdsByName = new Dictionary<string, IReadOnlyList<Guid>>(StringComparer.OrdinalIgnoreCase)
        {
            ["Alpha"] = [OpenSprint]
        },
        OpenSprintIds = openSprints ?? [OpenSprint],
        ClosedSprintIds = closedSprints ?? [ClosedSprint],
        TicketIdsByNumber = new Dictionary<string, IReadOnlyList<Guid>>(StringComparer.OrdinalIgnoreCase)
        {
            ["HD-9"] = [Subtask],
            ["HD-S"] = [Source],
            ["HD-T"] = [Target],
            ["HD-O"] = [Other]
        },
        ParentTicketIdByTicketId = new Dictionary<Guid, Guid?>
        {
            [Epic] = null,
            [Story] = Epic,
            [Subtask] = Story
        },
        IssueLinkTypes =
        [
            new TicketJqlIssueLinkTypeName(BlocksType, "blocks", "blocks", "is blocked by", false),
            new TicketJqlIssueLinkTypeName(RelatesType, "relates", "relates to", "relates to", true)
        ],
        IssueLinkEdges =
        [
            new TicketJqlIssueLinkEdge(BlocksType, Source, Target),
            new TicketJqlIssueLinkEdge(RelatesType, Source, Other)
        ]
    };

    private static readonly Guid BlocksType = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid RelatesType = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid Source = Guid.Parse("33333333-3333-3333-3333-333333333111");
    private static readonly Guid Target = Guid.Parse("33333333-3333-3333-3333-333333333222");
    private static readonly Guid Other = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid Alone = Guid.Parse("33333333-3333-3333-3333-333333333444");

    private static List<Guid> Ids(TicketJqlParseResult bound)
    {
        if (bound.Filter is TicketJqlConstantNode constant)
        {
            return constant.Value ? [Source, Target, Other, Alone] : [];
        }

        var compare = bound.Filter.ShouldBeOfType<TicketJqlCompareNode>();
        compare.Field.Canonical.ShouldBe("id");
        var ids = compare.Values.Select(value => value.Guid!.Value).ToList();
        return compare.Operator == TicketJqlOperator.NotIn
            ? new[] { Source, Target, Other, Alone }.Except(ids).ToList()
            : ids;
    }

    private static IEnumerable<Guid> Expected(string shape) => shape switch
    {
        "source" => [Source],
        "target" => [Target],
        "both" => [Source, Other],
        "either" => [Source, Target],
        "not-source" => [Target, Other, Alone],
        "not-target" => [Source, Other, Alone],
        "none" => [Alone],
        "any" => [Source, Target, Other],
        "partners" => [Target, Other],
        "not-partners" => [Source, Alone],
        "empty" => [],
        _ => []
    };

    private static IEnumerable<Guid> Ends(TicketJqlParseResult bound)
    {
        var and = bound.Filter.ShouldBeOfType<TicketJqlAndNode>();
        HashSet<Guid>? shared = null;
        foreach (var term in and.Terms)
        {
            var compare = term.ShouldBeOfType<TicketJqlCompareNode>();
            compare.Field.Canonical.ShouldBe("id");
            compare.Operator.ShouldBe(TicketJqlOperator.In);
            var ids = compare.Values.Select(value => value.Guid!.Value).ToHashSet();
            shared = shared == null ? ids : shared.Intersect(ids).ToHashSet();
        }

        return shared!.OrderBy(id => id);
    }

    private static List<string> Inserts(IReadOnlyList<TicketJqlSuggestion> suggestions) =>
        suggestions.Select(item => item.Insert).ToList();
}
