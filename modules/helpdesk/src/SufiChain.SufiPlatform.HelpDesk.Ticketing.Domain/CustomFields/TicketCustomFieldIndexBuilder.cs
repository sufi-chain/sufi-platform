using System.Globalization;
using System.Text.Json;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.CustomFields;

public sealed class TicketCustomFieldSchemaField
{
    public required string Name { get; init; }

    public TicketCustomFieldValueKind Kind { get; init; }

    public bool IsIndexable { get; init; }

    public bool AllowsMany { get; init; }
}

public sealed class TicketCustomFieldIndexDraft
{
    public required string FieldKey { get; init; }

    public string? TextValue { get; init; }

    public decimal? NumericValue { get; init; }

    public DateTime? DateValue { get; init; }

    public Guid? GuidValue { get; init; }

    public int ValueOrdinal { get; init; }
}

public static class TicketCustomFieldIndexBuilder
{
    public static IReadOnlyList<TicketCustomFieldIndexDraft> Build(
        IEnumerable<TicketCustomFieldSchemaField> fields,
        IReadOnlyDictionary<string, object?> values)
    {
        var rows = new List<TicketCustomFieldIndexDraft>();
        foreach (var field in fields.Where(item => item.IsIndexable && !string.IsNullOrWhiteSpace(item.Name)))
        {
            if (!values.TryGetValue(field.Name, out var raw) || raw == null)
            {
                continue;
            }

            var parts = field.AllowsMany ? SplitMany(raw) : [raw];
            var ordinal = 0;
            foreach (var part in parts)
            {
                var draft = Map(field, part, ordinal);
                if (draft == null)
                {
                    continue;
                }

                rows.Add(draft);
                ordinal++;
            }
        }

        return rows;
    }

    private static TicketCustomFieldIndexDraft? Map(TicketCustomFieldSchemaField field, object raw, int ordinal)
    {
        var text = AsText(raw);
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        decimal? numeric = null;
        DateTime? date = null;
        Guid? guid = null;
        switch (field.Kind)
        {
            case TicketCustomFieldValueKind.Numeric:
                if (bool.TryParse(text, out var flag))
                {
                    numeric = flag ? 1m : 0m;
                }
                else if (decimal.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out var number))
                {
                    numeric = number;
                }
                else
                {
                    return null;
                }

                break;
            case TicketCustomFieldValueKind.Date:
                if (!DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed))
                {
                    return null;
                }

                date = parsed.Kind == DateTimeKind.Unspecified
                    ? DateTime.SpecifyKind(parsed, DateTimeKind.Utc)
                    : parsed.ToUniversalTime();
                break;
            case TicketCustomFieldValueKind.Guid:
                if (!Guid.TryParse(text, out var parsedGuid))
                {
                    return null;
                }

                guid = parsedGuid;
                break;
        }

        return new TicketCustomFieldIndexDraft
        {
            FieldKey = field.Name,
            TextValue = text,
            NumericValue = numeric,
            DateValue = date,
            GuidValue = guid,
            ValueOrdinal = ordinal
        };
    }

    private static IReadOnlyList<object> SplitMany(object raw)
    {
        if (raw is JsonElement element && element.ValueKind == JsonValueKind.Array)
        {
            return element.EnumerateArray().Select(item => (object)item).ToList();
        }

        if (raw is System.Collections.IEnumerable sequence && raw is not string)
        {
            return sequence.Cast<object>().ToList();
        }

        var text = AsText(raw);
        if (text.Contains(',', StringComparison.Ordinal))
        {
            return text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Cast<object>()
                .ToList();
        }

        return [raw];
    }

    private static string AsText(object raw)
    {
        if (raw is JsonElement element)
        {
            return element.ValueKind switch
            {
                JsonValueKind.String => element.GetString() ?? string.Empty,
                JsonValueKind.Number => element.GetRawText(),
                JsonValueKind.True => "true",
                JsonValueKind.False => "false",
                JsonValueKind.Null => string.Empty,
                _ => element.GetRawText()
            };
        }

        return Convert.ToString(raw, CultureInfo.InvariantCulture) ?? string.Empty;
    }
}
