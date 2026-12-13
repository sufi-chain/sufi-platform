using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.MongoDB.Search;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

public class MongoTicketJqlTranslatorTests
{
    [Fact]
    public async Task Equality_uses_the_ticket_field_and_the_enum_number()
    {
        var document = await RenderAsync("priority = High");
        document.ElementCount.ShouldBe(1);
        document.GetElement(0).Name.ShouldBe("Priority");
        document["Priority"].ToInt32().ShouldBe((int)TicketPriority.High);
    }

    [Fact]
    public async Task Contains_escapes_regex_metacharacters()
    {
        var document = await RenderAsync("subject ~ \"a.b+c\"");
        document["Subject"].AsBsonRegularExpression.Pattern.ShouldBe(@"a\.b\+c");
    }

    [Fact]
    public async Task And_or_and_not_use_mongo_boolean_operators()
    {
        var conjunction = await RenderAsync("priority = High AND assignee IS EMPTY");
        conjunction.Names.ShouldContain("Priority");
        conjunction.Names.ShouldContain("AssignedAgentId");
        (await RenderAsync("priority = High OR priority = Low")).Names.ShouldContain("$or");
        var negated = (await RenderAsync("NOT priority = Low")).ToString();
        (negated.Contains("$ne", StringComparison.Ordinal)
            || negated.Contains("$nor", StringComparison.Ordinal)
            || negated.Contains("$not", StringComparison.Ordinal)).ShouldBeTrue(negated);
    }

    [Fact]
    public async Task In_and_empty_use_the_set_operators()
    {
        var members = await RenderAsync("priority IN (High, Urgent)");
        members.ToString().ShouldContain("$in");
        var values = members["Priority"]["$in"].AsBsonArray.Select(value => value.ToInt32()).ToList();
        values.ShouldBe([(int)TicketPriority.High, (int)TicketPriority.Urgent]);

        var empty = await RenderAsync("assignee IS EMPTY");
        empty.ToString().ShouldContain("null");
    }

    [Fact]
    public async Task Dates_use_a_comparison_operator()
    {
        var document = await RenderAsync("created >= \"2026-01-01\"");
        document.ToString().ShouldContain("$gte");
    }

    [Fact]
    public async Task Empty_query_is_an_empty_filter_and_sorts_newest_first()
    {
        var filter = MongoTicketJqlTranslator.Translate(null);
        Render(filter).ElementCount.ShouldBe(0);

        var sort = Render(MongoTicketJqlTranslator.TranslateSort(null));
        sort["CreationTime"].ToInt32().ShouldBe(-1);
        sort["_id"].ToInt32().ShouldBe(-1);
    }

    [Fact]
    public async Task Order_by_priority_descending_sorts_that_field_first()
    {
        var compiled = await CompileAsync("ORDER BY priority DESC");
        var sort = Render(MongoTicketJqlTranslator.TranslateSort(compiled.Order));
        sort.GetElement(0).Name.ShouldBe("Priority");
        sort["Priority"].ToInt32().ShouldBe(-1);
    }

    [Fact]
    public async Task A_false_constant_matches_no_ids()
    {
        var document = Render(MongoTicketJqlTranslator.Translate(new TicketJqlConstantNode(false)));
        document.ToString().ShouldContain("$in");
    }

    [Fact]
    public async Task String_equality_uses_the_number_field()
    {
        var document = await RenderAsync("number = \"HD-1\"");
        document["Number"].AsString.ShouldBe("HD-1");
    }

    private static async Task<BsonDocument> RenderAsync(string query)
    {
        var compiled = await CompileAsync(query);
        compiled.Success.ShouldBeTrue(string.Join(",", compiled.Errors.Select(error => error.Code)));
        return Render(MongoTicketJqlTranslator.Translate(compiled.Filter));
    }

    private static async Task<TicketJqlCompilation> CompileAsync(string query) =>
        await TicketJqlCompiler.CompileAsync(query, new TicketJqlBindContext
        {
            UtcNow = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc)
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
