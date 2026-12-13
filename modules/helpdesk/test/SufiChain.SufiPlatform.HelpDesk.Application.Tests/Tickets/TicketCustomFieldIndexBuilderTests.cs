using System.Text.Json;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.CustomFields;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Tickets;

public class TicketCustomFieldIndexBuilderTests
{
    [Fact]
    public void Text_numeric_date_and_guid_land_in_typed_columns()
    {
        var when = new DateTime(2026, 12, 3, 8, 30, 0, DateTimeKind.Utc);
        var id = Guid.NewGuid();
        var rows = TicketCustomFieldIndexBuilder.Build(
            [
                Field("title", TicketCustomFieldValueKind.Text),
                Field("points", TicketCustomFieldValueKind.Numeric),
                Field("due", TicketCustomFieldValueKind.Date),
                Field("owner", TicketCustomFieldValueKind.Guid)
            ],
            new Dictionary<string, object?>
            {
                ["title"] = "Login",
                ["points"] = "2.5",
                ["due"] = when.ToString("O"),
                ["owner"] = id.ToString("D")
            });

        rows.Single(row => row.FieldKey == "title").TextValue.ShouldBe("Login");
        rows.Single(row => row.FieldKey == "points").NumericValue.ShouldBe(2.5m);
        rows.Single(row => row.FieldKey == "due").DateValue.ShouldBe(when);
        rows.Single(row => row.FieldKey == "owner").GuidValue.ShouldBe(id);
    }

    [Fact]
    public void A_comma_list_becomes_one_row_per_value()
    {
        var rows = TicketCustomFieldIndexBuilder.Build(
            [Field("tags", TicketCustomFieldValueKind.Text, allowsMany: true)],
            new Dictionary<string, object?> { ["tags"] = "alpha, beta" });

        rows.Count.ShouldBe(2);
        rows[0].ValueOrdinal.ShouldBe(0);
        rows[0].TextValue.ShouldBe("alpha");
        rows[1].ValueOrdinal.ShouldBe(1);
        rows[1].TextValue.ShouldBe("beta");
    }

    [Fact]
    public void A_json_array_splits_and_a_flag_becomes_zero_or_one()
    {
        using var document = JsonDocument.Parse("""["one","two"]""");
        var rows = TicketCustomFieldIndexBuilder.Build(
            [
                Field("labels", TicketCustomFieldValueKind.Text, allowsMany: true),
                Field("ready", TicketCustomFieldValueKind.Numeric)
            ],
            new Dictionary<string, object?>
            {
                ["labels"] = document.RootElement.Clone(),
                ["ready"] = "true"
            });

        rows.Where(row => row.FieldKey == "labels").Select(row => row.TextValue).ShouldBe(["one", "two"]);
        rows.Single(row => row.FieldKey == "ready").NumericValue.ShouldBe(1m);
    }

    [Fact]
    public void A_field_that_is_not_indexable_is_skipped()
    {
        var rows = TicketCustomFieldIndexBuilder.Build(
            [Field("note", TicketCustomFieldValueKind.Text, indexable: false)],
            new Dictionary<string, object?> { ["note"] = "hidden" });

        rows.ShouldBeEmpty();
    }

    private static TicketCustomFieldSchemaField Field(
        string name,
        TicketCustomFieldValueKind kind,
        bool indexable = true,
        bool allowsMany = false) =>
        new()
        {
            Name = name,
            Kind = kind,
            IsIndexable = indexable,
            AllowsMany = allowsMany
        };
}
