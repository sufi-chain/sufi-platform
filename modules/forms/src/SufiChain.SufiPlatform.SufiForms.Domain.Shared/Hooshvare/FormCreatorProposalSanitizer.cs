using System.Text.RegularExpressions;

namespace SufiChain.SufiPlatform.SufiForms.Hooshvare;

/// <summary>
/// V310: model reasoning must not become a proposal field. Thinking blocks are removed
/// before the reply is parsed, and a field cell that is reasoning is replaced with a short type.
/// </summary>
public static class FormCreatorProposalSanitizer
{
    private static readonly Regex ThinkBlock = new(
        @"<\s*(think|thinking|reasoning)\b[^>]*>[\s\S]*?<\s*/\s*\1\s*>",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex Uncertainty = new(
        @"\b(i'm not sure|i am not sure|not sure whether|let me|i think|the user|whether this|should be a|could be a|long text or|short text or|unclear|i'll|i will choose|reasoning|thinking)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex Bullet = new(
        @"^(\s*[-*]\s+)(\*\*)?([^*\n:]{1,80}?)(\*\*)?\s*[:：\-–—]\s+(.+)$",
        RegexOptions.Compiled);

    public static string SanitizeRaw(string? response)
    {
        var text = ThinkBlock.Replace(response ?? string.Empty, string.Empty);
        return text.Trim();
    }

    public static string SanitizeProposal(string? proposal)
    {
        if (string.IsNullOrWhiteSpace(proposal))
        {
            return proposal ?? string.Empty;
        }

        var lines = SanitizeRaw(proposal).Replace("\r\n", "\n").Split('\n');
        var kept = new List<string>(lines.Length);
        foreach (var line in lines)
        {
            if (IsTableRow(line) && !IsSeparator(line))
            {
                var sanitized = SanitizeRow(line);
                if (sanitized.Length > 0)
                {
                    kept.Add(sanitized);
                }

                continue;
            }

            var bullet = Bullet.Match(line);
            if (bullet.Success && IsReasoning(bullet.Groups[5].Value))
            {
                var name = bullet.Groups[3].Value.Trim();
                kept.Add(bullet.Groups[1].Value + bullet.Groups[2].Value + name + bullet.Groups[4].Value
                    + ": " + InferType(name));
                continue;
            }

            kept.Add(line);
        }

        return string.Join("\n", kept).Trim();
    }

    public static IReadOnlyList<(string Name, string Type)> Fields(string? proposal)
    {
        var fields = new List<(string Name, string Type)>();
        foreach (var line in SanitizeProposal(proposal).Replace("\r\n", "\n").Split('\n'))
        {
            if (!IsTableRow(line) || IsSeparator(line))
            {
                continue;
            }

            var cells = Split(line);
            if (cells.Count < 2 || IsHeader(cells[0]))
            {
                continue;
            }

            var name = cells[0].Trim();
            var type = cells[1].Trim();
            if (name.Length == 0 || name.Length > 80 || IsReasoning(name) || !IsAcceptableType(type))
            {
                continue;
            }

            fields.Add((name, type));
        }

        return fields;
    }

    private static string SanitizeRow(string line)
    {
        var cells = Split(line);
        if (cells.Count < 2)
        {
            return line;
        }

        var name = cells[0].Trim();
        if (IsHeader(name))
        {
            return line;
        }

        if (IsReasoning(name) || name.Length == 0 || name.Length > 80)
        {
            return string.Empty;
        }

        for (var index = 1; index < cells.Count; index++)
        {
            if (!IsReasoning(cells[index]))
            {
                continue;
            }

            cells[index] = index == 1 ? InferType(name) : string.Empty;
        }

        if (!IsAcceptableType(cells[1]))
        {
            cells[1] = InferType(name);
        }

        return "| " + string.Join(" | ", cells.ConvertAll(cell => cell.Trim())) + " |";
    }

    private static List<string> Split(string line)
    {
        var parts = line.Trim().Trim('|').Split('|');
        var cells = new List<string>(parts.Length);
        foreach (var part in parts)
        {
            cells.Add(part.Trim());
        }

        return cells;
    }

    private static bool IsTableRow(string line)
    {
        var trimmed = line.Trim();
        return trimmed.StartsWith("|", StringComparison.Ordinal) && trimmed.IndexOf('|', 1) > 0;
    }

    private static bool IsSeparator(string line) =>
        line.IndexOf("---", StringComparison.Ordinal) >= 0 && line.IndexOf('|') >= 0;

    private static bool IsHeader(string name) =>
        name.Equals("field", StringComparison.OrdinalIgnoreCase)
        || name.Equals("name", StringComparison.OrdinalIgnoreCase)
        || name.Equals("فیلد", StringComparison.Ordinal)
        || name.Equals("حقل", StringComparison.Ordinal)
        || name.Equals("campo", StringComparison.OrdinalIgnoreCase);

    public static bool IsReasoning(string? value)
    {
        var text = (value ?? string.Empty).Trim();
        if (text.Length == 0)
        {
            return false;
        }

        if (ThinkBlock.IsMatch(text))
        {
            return true;
        }

        if (text.Length > 180)
        {
            return true;
        }

        return text.Length > 80 && Uncertainty.IsMatch(text);
    }

    public static bool IsAcceptableType(string? value)
    {
        var text = (value ?? string.Empty).Trim();
        return text.Length > 0 && text.Length <= 40 && !IsReasoning(text) && text.Any(char.IsLetter);
    }

    public static string InferType(string? name)
    {
        var text = (name ?? string.Empty).Trim();
        var lower = text.ToLowerInvariant();
        if (lower.Contains("message") || text.Contains("پیام") || text.Contains("رسالة")
            || lower.Contains("mensaje"))
        {
            return "Long text";
        }

        if (lower.Contains("email") || text.Contains("ایمیل") || lower.Contains("correo"))
        {
            return "Email";
        }

        if (lower.Contains("phone") || text.Contains("تلفن") || text.Contains("هاتف"))
        {
            return "Phone";
        }

        return "Text";
    }
}
