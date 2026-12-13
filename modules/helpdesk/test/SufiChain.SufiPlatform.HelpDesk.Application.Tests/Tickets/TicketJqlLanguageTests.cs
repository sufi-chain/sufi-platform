using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

public class TicketJqlLanguageTests
{
    private static readonly Guid Open = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid Done = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid User = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    [Theory]
    [InlineData("priority = High")]
    [InlineData("priority != Low")]
    [InlineData("subject ~ \"printer\"")]
    [InlineData("assignee IS EMPTY")]
    [InlineData("assignee IS NOT EMPTY")]
    [InlineData("priority IN (High, Urgent)")]
    [InlineData("priority NOT IN (Low)")]
    [InlineData("NOT priority = Low")]
    [InlineData("priority = High AND assignee = currentUser()")]
    [InlineData("priority = High OR sla = Breached")]
    [InlineData("created >= \"2026-01-01\" ORDER BY priority DESC, created ASC")]
    [InlineData("cf.tier = \"gold\"")]
    [InlineData("")]
    [InlineData("   ")]
    public void Parser_accepts_the_supported_shapes(string query)
    {
        TicketJqlParser.Parse(query).Success.ShouldBeTrue();
    }

    [Fact]
    public void And_binds_tighter_than_or()
    {
        var root = CompareRoot("priority = High OR priority = Low AND status = open");
        var or = root.ShouldBeOfType<TicketJqlOrNode>();
        or.Terms.Count.ShouldBe(2);
        or.Terms[0].ShouldBeOfType<TicketJqlCompareNode>().Operator.ShouldBe(TicketJqlOperator.Equal);
        var and = or.Terms[1].ShouldBeOfType<TicketJqlAndNode>();
        and.Terms.Count.ShouldBe(2);
    }

    [Fact]
    public void Not_binds_tighter_than_and()
    {
        var root = CompareRoot("NOT priority = Low AND status = open");
        var and = root.ShouldBeOfType<TicketJqlAndNode>();
        and.Terms[0].ShouldBeOfType<TicketJqlNotNode>().Term.ShouldBeOfType<TicketJqlCompareNode>().Field.Canonical.ShouldBe("priority");
        and.Terms[1].ShouldBeOfType<TicketJqlCompareNode>().Field.Canonical.ShouldBe("status");
    }

    [Fact]
    public void Parentheses_group_or_under_not()
    {
        var root = CompareRoot("NOT (priority = High OR priority = Low)");
        var not = root.ShouldBeOfType<TicketJqlNotNode>();
        not.Term.ShouldBeOfType<TicketJqlOrNode>().Terms.Count.ShouldBe(2);
    }

    [Fact]
    public void Keywords_are_case_insensitive_and_aliases_resolve()
    {
        var compare = CompareRoot("summary ~ 'Printer' and reporter IS EMPTY").ShouldBeOfType<TicketJqlAndNode>();
        compare.Terms[0].ShouldBeOfType<TicketJqlCompareNode>().Field.Canonical.ShouldBe("subject");
        compare.Terms[1].ShouldBeOfType<TicketJqlCompareNode>().Field.Canonical.ShouldBe("requester");
    }

    [Fact]
    public void Quoted_text_unescapes()
    {
        var compare = CompareRoot("subject = \"a\\\"b\\n\"").ShouldBeOfType<TicketJqlCompareNode>();
        compare.Values[0].Text.ShouldBe("a\"b\n");
    }

    [Fact]
    public void Order_by_keeps_direction_and_defaults_to_ascending()
    {
        var parsed = Ok("priority = High ORDER BY priority DESC, created");
        parsed.Order.Count.ShouldBe(2);
        parsed.Order[0].Field.Canonical.ShouldBe("priority");
        parsed.Order[0].Descending.ShouldBeTrue();
        parsed.Order[1].Field.Canonical.ShouldBe("created");
        parsed.Order[1].Descending.ShouldBeFalse();
    }

    [Fact]
    public void Custom_field_prefix_and_unknown_names_stay_custom()
    {
        CompareRoot("cf.tier = \"gold\"").ShouldBeOfType<TicketJqlCompareNode>().Field.IsCustom.ShouldBeTrue();
        CompareRoot("cf.tier = \"gold\"").ShouldBeOfType<TicketJqlCompareNode>().Field.Canonical.ShouldBe("tier");
        CompareRoot("cf.in = \"x\"").ShouldBeOfType<TicketJqlCompareNode>().Field.Canonical.ShouldBe("in");
        CompareRoot("customerTier = \"gold\"").ShouldBeOfType<TicketJqlCompareNode>().Field.IsCustom.ShouldBeTrue();
    }

    [Fact]
    public void Empty_query_matches_every_ticket()
    {
        var parsed = Ok(" \n ");
        parsed.Filter.ShouldBeNull();
        parsed.Order.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("priority =", TicketJqlCodes.Expected)]
    [InlineData("priority = \"open", TicketJqlCodes.UnterminatedString)]
    [InlineData("priority IN ()", TicketJqlCodes.EmptyIn)]
    [InlineData("currentUser(1) = 1", TicketJqlCodes.FunctionArgs)]
    [InlineData("@@@", TicketJqlCodes.UnexpectedToken)]
    public void Parser_reports_the_failing_construct(string query, string code)
    {
        var parsed = TicketJqlParser.Parse(query);
        parsed.Success.ShouldBeFalse();
        parsed.Errors[0].Code.ShouldBe(code);
        parsed.Errors[0].Position.ShouldBeGreaterThan(0);
    }

    [Fact]
    public void Parser_rejects_a_query_past_the_length_limit()
    {
        var parsed = TicketJqlParser.Parse(new string('a', TicketJqlParser.MaxQueryLength + 1));
        parsed.Errors[0].Code.ShouldBe(TicketJqlCodes.TooLong);
    }

    [Fact]
    public void Binder_resolves_enums_dates_status_names_and_functions()
    {
        var bound = Bind("priority = high AND status = Open AND created >= \"2026-01-02\" AND assignee = currentUser() AND responseDue > now()");
        var and = bound.Filter.ShouldBeOfType<TicketJqlAndNode>();
        and.Terms[0].ShouldBeOfType<TicketJqlCompareNode>().Values[0].EnumNumber.ShouldBe((int)TicketPriority.High);
        and.Terms[1].ShouldBeOfType<TicketJqlCompareNode>().Values[0].Guid.ShouldBe(Open);
        and.Terms[2].ShouldBeOfType<TicketJqlCompareNode>().Values[0].Instant.ShouldBe(new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc));
        and.Terms[3].ShouldBeOfType<TicketJqlCompareNode>().Values[0].Guid.ShouldBe(User);
        and.Terms[4].ShouldBeOfType<TicketJqlCompareNode>().Values[0].Instant.ShouldBe(new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void Binder_expands_a_shared_status_name_into_in()
    {
        var context = Context();
        context = new TicketJqlBindContext
        {
            CurrentUserId = User,
            UtcNow = context.UtcNow,
            StatusIdsByName = new Dictionary<string, IReadOnlyList<Guid>>(StringComparer.OrdinalIgnoreCase)
            {
                ["open"] = [Open, Done]
            }
        };
        var bound = TicketJqlBinder.Bind(TicketJqlParser.Parse("status = open"), context);
        var compare = bound.Filter.ShouldBeOfType<TicketJqlCompareNode>();
        compare.Operator.ShouldBe(TicketJqlOperator.In);
        compare.Values.Select(value => value.Guid).ShouldBe([Open, Done]);
    }

    [Theory]
    [InlineData("priority ~ High", TicketJqlCodes.TypeMismatch)]
    [InlineData("priority = nope", TicketJqlCodes.UnknownValue)]
    [InlineData("status = missing", TicketJqlCodes.UnknownStatus)]
    [InlineData("assignee = currentUser()", TicketJqlCodes.CurrentUserRequired)]
    [InlineData("project = \"not-a-guid\"", TicketJqlCodes.InvalidGuid)]
    [InlineData("created = \"yesterday\"", TicketJqlCodes.InvalidDate)]
    [InlineData("assignee = nope()", TicketJqlCodes.UnknownFunction)]
    [InlineData("ORDER BY tier", TicketJqlCodes.CustomFieldSort)]
    public void Binder_rejects_values_the_field_cannot_use(string query, string code)
    {
        var context = query.Contains("currentUser", StringComparison.Ordinal)
            ? new TicketJqlBindContext { UtcNow = DateTime.UtcNow }
            : Context();
        var bound = TicketJqlBinder.Bind(TicketJqlParser.Parse(query), context);
        bound.Success.ShouldBeFalse();
        bound.Errors.ShouldContain(error => error.Code == code);
    }

    [Fact]
    public void Suggestions_follow_the_token_before_the_caret()
    {
        Inserts(TicketJqlSuggester.Suggest("pri", 3)).ShouldContain("priority ");
        Inserts(TicketJqlSuggester.Suggest("priority ", 9)).ShouldContain("= ");
        Inserts(TicketJqlSuggester.Suggest("priority ", 9)).ShouldNotContain("~ ");
        Inserts(TicketJqlSuggester.Suggest("subject ", 8)).ShouldContain("~ ");
        Inserts(TicketJqlSuggester.Suggest("priority = ", 11)).ShouldContain("High ");
        Inserts(TicketJqlSuggester.Suggest("priority = H", 12)).ShouldContain("High ");
        Inserts(TicketJqlSuggester.Suggest("priority = H", 12)).ShouldNotContain("Low ");
        Inserts(TicketJqlSuggester.Suggest("assignee = ", 11)).ShouldContain("currentUser() ");
        Inserts(TicketJqlSuggester.Suggest("created >= ", 11)).ShouldContain("now() ");
        Inserts(TicketJqlSuggester.Suggest("priority = High ", 17)).ShouldContain("ORDER BY ");
        Inserts(TicketJqlSuggester.Suggest("priority = High ORDER BY ", 26, ["open"])).ShouldContain("priority ");
        Inserts(TicketJqlSuggester.Suggest("status = ", 9, ["open", "done"])).ShouldContain("open ");
        TicketJqlSuggester.Suggest("subject = \"pri", 13).ShouldBeEmpty();
    }

    [Fact]
    public async Task Custom_field_without_an_index_is_a_diagnostic()
    {
        var compiled = await TicketJqlCompiler.CompileAsync("cf.tier = \"gold\"", Context(), customFields: null);
        compiled.Success.ShouldBeFalse();
        compiled.Errors[0].Code.ShouldBe(TicketJqlCodes.CustomFieldIndexMissing);
        compiled.Errors[0].Arguments[0].ShouldBe("tier");
    }

    [Fact]
    public async Task Custom_field_index_replaces_each_atom_with_matching_ticket_ids()
    {
        var gold = Guid.NewGuid();
        var index = new FakeIndex { Ids = [gold] };
        var compiled = await TicketJqlCompiler.CompileAsync(
            "priority = High OR cf.tier = \"gold\"",
            Context(),
            index);
        compiled.Success.ShouldBeTrue();
        index.Seen.Count.ShouldBe(1);
        index.Seen[0].FieldKey.ShouldBe("tier");
        index.Seen[0].Operator.ShouldBe(TicketJqlOperator.Equal);
        index.Seen[0].Values[0].Text.ShouldBe("gold");
        var or = compiled.Filter.ShouldBeOfType<TicketJqlOrNode>();
        or.Terms[0].ShouldBeOfType<TicketJqlCompareNode>().Field.Canonical.ShouldBe("priority");
        var ids = or.Terms[1].ShouldBeOfType<TicketJqlCompareNode>();
        ids.Field.Canonical.ShouldBe("id");
        ids.Operator.ShouldBe(TicketJqlOperator.In);
        ids.Values[0].Guid.ShouldBe(gold);
    }

    [Fact]
    public async Task Custom_field_not_wraps_the_id_match()
    {
        var index = new FakeIndex { Ids = [Guid.NewGuid()] };
        var compiled = await TicketJqlCompiler.CompileAsync("NOT cf.tier IS EMPTY", Context(), index);
        compiled.Filter.ShouldBeOfType<TicketJqlNotNode>()
            .Term.ShouldBeOfType<TicketJqlCompareNode>().Operator.ShouldBe(TicketJqlOperator.In);
        index.Seen[0].Operator.ShouldBe(TicketJqlOperator.IsEmpty);
    }

    [Fact]
    public async Task Custom_field_with_no_matching_ids_is_a_false_constant()
    {
        var compiled = await TicketJqlCompiler.CompileAsync("cf.tier = \"gold\" AND priority = High", Context(), new FakeIndex());
        var and = compiled.Filter.ShouldBeOfType<TicketJqlAndNode>();
        and.Terms[0].ShouldBeOfType<TicketJqlConstantNode>().Value.ShouldBeFalse();
        and.Terms[1].ShouldBeOfType<TicketJqlCompareNode>().Field.Canonical.ShouldBe("priority");
    }

    private static TicketJqlNode CompareRoot(string query) => Ok(query).Filter!;

    private static TicketJqlParseResult Ok(string query)
    {
        var parsed = TicketJqlParser.Parse(query);
        parsed.Success.ShouldBeTrue(string.Join(",", parsed.Errors.Select(error => error.Code)));
        return parsed;
    }

    private static TicketJqlParseResult Bind(string query) =>
        TicketJqlBinder.Bind(TicketJqlParser.Parse(query), Context());

    private static TicketJqlBindContext Context() => new()
    {
        CurrentUserId = User,
        UtcNow = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc),
        StatusIdsByName = new Dictionary<string, IReadOnlyList<Guid>>(StringComparer.OrdinalIgnoreCase)
        {
            ["open"] = [Open],
            ["done"] = [Done]
        }
    };

    private static List<string> Inserts(IReadOnlyList<TicketJqlSuggestion> suggestions) =>
        suggestions.Select(item => item.Insert).ToList();

    private sealed class FakeIndex : ITicketJqlCustomFieldIndex
    {
        public bool IsAvailable => true;

        public List<TicketJqlCustomFieldPredicate> Seen { get; } = [];

        public IReadOnlyCollection<Guid> Ids { get; set; } = [];

        public Task<IReadOnlyCollection<Guid>> MatchAsync(TicketJqlCustomFieldPredicate predicate, CancellationToken cancellationToken = default)
        {
            Seen.Add(predicate);
            return Task.FromResult(Ids);
        }
    }
}
