using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Tickets;

public class TicketCustomFieldJqlMatcherTests
{
    private static readonly Guid Gold = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid Silver = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid Plain = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    [Fact]
    public void Equal_contains_and_numeric_compare_use_the_indexed_column()
    {
        var rows = new List<TicketCustomFieldJqlRow>
        {
            new(Gold, "gold", null, null, null),
            new(Silver, "silver", 2m, null, null),
            new(Gold, null, 5m, null, null)
        };

        Match(rows, TicketJqlOperator.Equal, TicketJqlValue.String("gold")).ShouldBe([Gold]);
        Match(rows, TicketJqlOperator.Contains, TicketJqlValue.String("il")).ShouldBe([Silver]);
        Match(rows, TicketJqlOperator.GreaterThan, TicketJqlValue.Numeric(3m)).ShouldBe([Gold]);
        Match(rows, TicketJqlOperator.NotEqual, TicketJqlValue.String("gold")).ShouldBe([Silver]);
    }

    [Fact]
    public void Empty_is_every_ticket_with_no_row_and_in_matches_any_value()
    {
        var rows = new List<TicketCustomFieldJqlRow>
        {
            new(Gold, "gold", null, null, null),
            new(Silver, "silver", null, null, null)
        };
        var all = new[] { Gold, Silver, Plain };

        TicketCustomFieldJqlMatcher.Match(rows, all, TicketJqlOperator.IsEmpty, []).ShouldBe([Plain]);
        TicketCustomFieldJqlMatcher.Match(rows, all, TicketJqlOperator.IsNotEmpty, []).ShouldBe([Gold, Silver], ignoreOrder: true);
        Match(rows, TicketJqlOperator.In, TicketJqlValue.String("gold"), TicketJqlValue.String("silver"))
            .ShouldBe([Gold, Silver], ignoreOrder: true);
    }

    [Fact]
    public void A_guid_value_matches_the_guid_column()
    {
        var owner = Guid.NewGuid();
        var rows = new List<TicketCustomFieldJqlRow> { new(Gold, null, null, null, owner) };

        Match(rows, TicketJqlOperator.Equal, TicketJqlValue.Id(owner)).ShouldBe([Gold]);
    }

    private static IReadOnlyCollection<Guid> Match(
        IReadOnlyList<TicketCustomFieldJqlRow> rows,
        TicketJqlOperator op,
        params TicketJqlValue[] values) =>
        TicketCustomFieldJqlMatcher.Match(rows, [Gold, Silver, Plain], op, values);
}
