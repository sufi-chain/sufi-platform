using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;

/// <summary>
/// Contact CSV template and reader. Headers are the canonical property names or the
/// display labels stored in the Contacts localization files (en, fa, ar, es).
/// </summary>
public static class ContactCsv
{
    public static readonly string[] Columns =
    {
        "DisplayName",
        "FirstName",
        "Surname",
        "Email",
        "PhoneNumber",
        "Latitude",
        "Longitude",
        "LocationLabel"
    };

    public const string SampleRow = "Sample Contact,Sample,Surname,sample@example.com,+989120000000,35.6892,51.3890,Tehran";

    private static readonly Lazy<Dictionary<string, int>> HeaderMap = new(LoadHeaderMap);

    public static string BuildTemplate(Func<string, string> header)
    {
        var labels = string.Join(",", Columns.Select(key => header(key) ?? key));
        return "\uFEFF" + labels + "\n" + SampleRow + "\n";
    }

    public static bool ExceedsSize(string? csvContent) =>
        !string.IsNullOrEmpty(csvContent) &&
        Encoding.UTF8.GetByteCount(csvContent) > ContactsConsts.MaxImportFileBytes;

    public static IReadOnlyList<ContactCsvLine> Parse(string? csvContent)
    {
        var lines = new List<ContactCsvLine>();
        if (string.IsNullOrWhiteSpace(csvContent) || ExceedsSize(csvContent))
        {
            return lines;
        }

        var text = csvContent!;
        if (text[0] == '\uFEFF')
        {
            text = text.Substring(1);
        }

        text = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        var rawLines = text.Split('\n');
        string[]? headerMap = null;
        var delimiter = ',';

        for (var index = 0; index < rawLines.Length; index++)
        {
            var raw = rawLines[index];
            if (string.IsNullOrWhiteSpace(raw))
            {
                continue;
            }

            var lineNumber = index + 1;
            if (headerMap == null)
            {
                delimiter = DetectDelimiter(raw);
                headerMap = MapHeader(ParseFields(raw, delimiter));
                continue;
            }

            var fields = ParseFields(raw, delimiter);
            var values = new string[Columns.Length];
            for (var field = 0; field < fields.Length && field < headerMap.Length; field++)
            {
                var column = HeaderIndex(headerMap[field], field);
                if (column >= 0 && column < values.Length && string.IsNullOrEmpty(values[column]))
                {
                    values[column] = fields[field].Trim();
                }
            }

            var displayName = values[0];
            if (string.IsNullOrWhiteSpace(displayName))
            {
                lines.Add(ContactCsvLine.MissingName(lineNumber));
                continue;
            }

            lines.Add(new ContactCsvLine
            {
                LineNumber = lineNumber,
                DisplayName = displayName.Trim(),
                FirstName = EmptyToNull(values[1]),
                Surname = EmptyToNull(values[2]),
                Email = EmptyToNull(values[3]),
                PhoneNumber = EmptyToNull(values[4]),
                Latitude = EmptyToNull(values[5]),
                Longitude = EmptyToNull(values[6]),
                LocationLabel = EmptyToNull(values[7])
            });
        }

        return lines;
    }

    private static string[] MapHeader(string[] fields)
    {
        var map = new string[fields.Length];
        for (var i = 0; i < fields.Length; i++)
        {
            map[i] = fields[i].Trim().TrimStart('\uFEFF');
        }

        return map;
    }

    private static int HeaderIndex(string header, int position)
    {
        if (HeaderMap.Value.TryGetValue(header, out var column))
        {
            return column;
        }

        return position;
    }

    private static Dictionary<string, int> LoadHeaderMap()
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < Columns.Length; i++)
        {
            map[Columns[i]] = i;
        }

        var assembly = typeof(ContactCsv).Assembly;
        foreach (var name in assembly.GetManifestResourceNames())
        {
            if (name.IndexOf("Localization.Contacts.", StringComparison.Ordinal) < 0 ||
                !name.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            using var stream = assembly.GetManifestResourceStream(name);
            if (stream == null)
            {
                continue;
            }

            using var reader = new StreamReader(stream, Encoding.UTF8);
            var json = reader.ReadToEnd();
            for (var i = 0; i < Columns.Length; i++)
            {
                var label = JsonString(json, Columns[i]);
                if (!string.IsNullOrWhiteSpace(label))
                {
                    map[label.Trim()] = i;
                }
            }
        }

        return map;
    }

    private static string? JsonString(string json, string key)
    {
        var needle = "\"" + key + "\"";
        var index = 0;
        while ((index = json.IndexOf(needle, index, StringComparison.Ordinal)) >= 0)
        {
            var after = index + needle.Length;
            while (after < json.Length && char.IsWhiteSpace(json[after]))
            {
                after++;
            }

            if (after >= json.Length || json[after] != ':')
            {
                index = after;
                continue;
            }

            after++;
            while (after < json.Length && char.IsWhiteSpace(json[after]))
            {
                after++;
            }

            if (after >= json.Length || json[after] != '"')
            {
                index = after;
                continue;
            }

            var builder = new StringBuilder();
            for (var i = after + 1; i < json.Length; i++)
            {
                var ch = json[i];
                if (ch == '\\' && i + 1 < json.Length)
                {
                    builder.Append(json[++i]);
                    continue;
                }

                if (ch == '"')
                {
                    return builder.ToString();
                }

                builder.Append(ch);
            }

            return null;
        }

        return null;
    }

    private static char DetectDelimiter(string line)
    {
        var commas = 0;
        var semicolons = 0;
        var quoted = false;
        foreach (var ch in line)
        {
            if (ch == '"')
            {
                quoted = !quoted;
                continue;
            }

            if (quoted)
            {
                continue;
            }

            if (ch == ',')
            {
                commas++;
            }
            else if (ch == ';')
            {
                semicolons++;
            }
        }

        return semicolons > commas ? ';' : ',';
    }

    private static string[] ParseFields(string line, char delimiter)
    {
        var values = new List<string>();
        var current = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (ch == '"')
            {
                if (quoted && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                    continue;
                }

                quoted = !quoted;
                continue;
            }

            if (ch == delimiter && !quoted)
            {
                values.Add(current.ToString());
                current.Clear();
                continue;
            }

            current.Append(ch);
        }

        values.Add(current.ToString());
        return values.ToArray();
    }

    private static string? EmptyToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed class ContactCsvLine
{
    public int LineNumber { get; set; }

    public bool MissingDisplayName { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public string? FirstName { get; set; }

    public string? Surname { get; set; }

    public string? Email { get; set; }

    public string? PhoneNumber { get; set; }

    public string? Latitude { get; set; }

    public string? Longitude { get; set; }

    public string? LocationLabel { get; set; }

    public static ContactCsvLine MissingName(int lineNumber) =>
        new() { LineNumber = lineNumber, MissingDisplayName = true };
}
