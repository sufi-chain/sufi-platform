using System.Globalization;
using System.Text;
using System.Text.Json;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Records;

namespace SufiChain.SufiPlatform.SufiForms.Jobs;

/// <summary>
/// CSV encode/decode helpers for form record import/export (no third-party CSV package).
/// Complex values are JSON-encoded in a single cell; Password fields are omitted by default.
/// </summary>
public static class FormRecordCsvHelper
{
    public static string BuildCsv(
        FormDefinition definition,
        IReadOnlyList<FormRecord> records,
        bool includePasswords = false,
        IReadOnlyDictionary<Guid, string>? tagsByRecordId = null,
        IReadOnlyDictionary<Guid, string>? organizationUnitNames = null)
    {
        var fields = definition.Fields
            .Where(f => !IsLayout(f.FieldType))
            .Where(f => includePasswords || f.FieldType != FormFieldType.Password)
            .OrderBy(f => f.DisplayOrder)
            .ToList();

        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", fields.Select(f => Escape(f.Name)).Prepend(Escape("Id")).Append(Escape("Tags"))));

        foreach (var record in records)
        {
            var values = Deserialize(record.ValuesJson);
            var cells = new List<string> { Escape(record.Id.ToString()) };
            foreach (var field in fields)
            {
                values.TryGetValue(field.Name, out var raw);
                cells.Add(Escape(EncodeCell(field.FieldType, raw, organizationUnitNames)));
            }

            string? tags = null;
            tagsByRecordId?.TryGetValue(record.Id, out tags);
            cells.Add(Escape(tags ?? string.Empty));
            sb.AppendLine(string.Join(",", cells));
        }

        return sb.ToString();
    }

    /// <summary>
    /// Tag names for each data row, aligned with <see cref="ParseCsv"/>. Names are split on ';' or '|'.
    /// </summary>
    public static List<List<string>> ParseTagColumn(string csv)
    {
        var lines = SplitLines(csv);
        if (lines.Count < 2)
        {
            return [];
        }

        var headers = ParseRow(lines[0]);
        var tagIndex = -1;
        for (var i = 0; i < headers.Count; i++)
        {
            if (string.Equals(headers[i], "Tags", StringComparison.OrdinalIgnoreCase)
                || string.Equals(headers[i], "Tag", StringComparison.OrdinalIgnoreCase))
            {
                tagIndex = i;
                break;
            }
        }

        var rows = new List<List<string>>();
        for (var i = 1; i < lines.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i]))
            {
                continue;
            }

            if (tagIndex < 0)
            {
                rows.Add([]);
                continue;
            }

            var cells = ParseRow(lines[i]);
            var cell = tagIndex < cells.Count ? cells[tagIndex] : string.Empty;
            rows.Add(cell
                .Split([';', '|'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList());
        }

        return rows;
    }

    public static List<Dictionary<string, object?>> ParseCsv(FormDefinition definition, string csv, bool includePasswords = false)
    {
        var lines = SplitLines(csv);
        if (lines.Count < 2)
        {
            return [];
        }

        var headers = ParseRow(lines[0]);
        var fields = definition.Fields
            .Where(f => !IsLayout(f.FieldType))
            .Where(f => includePasswords || f.FieldType != FormFieldType.Password)
            .ToDictionary(f => f.Name, f => f, StringComparer.OrdinalIgnoreCase);

        var rows = new List<Dictionary<string, object?>>();
        for (var i = 1; i < lines.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i]))
            {
                continue;
            }

            var cells = ParseRow(lines[i]);
            var values = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            for (var c = 0; c < headers.Count && c < cells.Count; c++)
            {
                var header = headers[c];
                if (string.Equals(header, "Id", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!fields.TryGetValue(header, out var field))
                {
                    continue;
                }

                values[field.Name] = DecodeCell(field.FieldType, cells[c]);
            }

            rows.Add(values);
        }

        return rows;
    }

    private static string EncodeCell(
        FormFieldType type,
        object? value,
        IReadOnlyDictionary<Guid, string>? organizationUnitNames)
    {
        if (value is null)
        {
            return string.Empty;
        }

        if (organizationUnitNames != null && FormRecordOrganizationUnitDisplay.IsOrganizationUnitField(type))
        {
            return FormRecordOrganizationUnitDisplay.Join(
                FormRecordOrganizationUnitDisplay.ReadIds(value),
                organizationUnitNames);
        }

        return type switch
        {
            FormFieldType.Text or FormFieldType.TextArea or FormFieldType.RichText or FormFieldType.Email
                or FormFieldType.Phone or FormFieldType.Url or FormFieldType.Select or FormFieldType.Radio
                or FormFieldType.Status or FormFieldType.Country or FormFieldType.Date or FormFieldType.DateTime
                or FormFieldType.Time or FormFieldType.JalaliDate => value.ToString() ?? string.Empty,
            FormFieldType.Integer or FormFieldType.Decimal or FormFieldType.Percentage or FormFieldType.Boolean
                or FormFieldType.Checkbox => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty,
            _ => JsonSerializer.Serialize(value)
        };
    }

    private static object? DecodeCell(FormFieldType type, string cell)
    {
        if (string.IsNullOrWhiteSpace(cell))
        {
            return null;
        }

        return type switch
        {
            FormFieldType.Integer => long.TryParse(cell, NumberStyles.Any, CultureInfo.InvariantCulture, out var l) ? l : cell,
            FormFieldType.Decimal or FormFieldType.Percentage => decimal.TryParse(cell, NumberStyles.Any, CultureInfo.InvariantCulture, out var d) ? d : cell,
            FormFieldType.Boolean or FormFieldType.Checkbox or FormFieldType.Switch or FormFieldType.Consent
                => bool.TryParse(cell, out var b) ? b : cell,
            FormFieldType.Text or FormFieldType.TextArea or FormFieldType.RichText or FormFieldType.Email
                or FormFieldType.Phone or FormFieldType.Url or FormFieldType.Select or FormFieldType.Radio
                or FormFieldType.Status or FormFieldType.Country or FormFieldType.Date or FormFieldType.DateTime
                or FormFieldType.Time or FormFieldType.JalaliDate => cell,
            _ => JsonSerializer.Deserialize<object>(cell) ?? cell
        };
    }

    private static Dictionary<string, object?> Deserialize(string json) =>
        string.IsNullOrWhiteSpace(json)
            ? new Dictionary<string, object?>()
            : JsonSerializer.Deserialize<Dictionary<string, object?>>(json) ?? new();

    private static bool IsLayout(FormFieldType type) =>
        type is FormFieldType.Section or FormFieldType.Divider or FormFieldType.HelpText
            or FormFieldType.PageBreak or FormFieldType.WizardStep or FormFieldType.Columns;

    private static string Escape(string? value)
    {
        value ??= string.Empty;
        if (value.Contains('"') || value.Contains(',') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        return value;
    }

    private static List<string> SplitLines(string csv) =>
        csv.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n', StringSplitOptions.None).ToList();

    private static List<string> ParseRow(string line)
    {
        var result = new List<string>();
        var sb = new StringBuilder();
        var inQuotes = false;
        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (inQuotes)
            {
                if (ch == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        sb.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    sb.Append(ch);
                }
            }
            else if (ch == '"')
            {
                inQuotes = true;
            }
            else if (ch == ',')
            {
                result.Add(sb.ToString());
                sb.Clear();
            }
            else
            {
                sb.Append(ch);
            }
        }

        result.Add(sb.ToString());
        return result;
    }
}
