using System.Globalization;
using System.Text.RegularExpressions;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;

/// <summary>
/// Reader display of a public article. The RAG index keeps the original markdown, including the AI-context section.
/// </summary>
public sealed class KnowledgeBasePublicDisplayOptions
{
    public bool HideAiContextSection { get; set; } = true;
}

public sealed class KbPublicHeading
{
    public KbPublicHeading(int level, string text, string id)
    {
        Level = level;
        Text = text;
        Id = id;
    }

    public int Level { get; }

    public string Text { get; }

    public string Id { get; }
}

public static class KbPublicArticleText
{
    private static readonly string[] AiContextHeadings =
    {
        "ai knowledge section",
        "ai context",
        "ai-context",
        "ai context section",
        "sección de conocimiento de ia",
        "seccion de conocimiento de ia",
        "قسم معرفة الذكاء الاصطناعي",
        "بخش دانش هوش مصنوعی"
    };

    public static string ForIndex(string? markdown)
    {
        return markdown ?? string.Empty;
    }

    public static string ForReaders(string? markdown, bool hideAiContextSection = true)
    {
        var text = (markdown ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n');
        if (hideAiContextSection)
        {
            text = WithoutAiContext(text);
        }

        return DemoteBodyTitle(text);
    }

    public static IReadOnlyList<KbPublicHeading> ExtractHeadings(string? markdown)
    {
        var headings = new List<KbPublicHeading>();
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (level, text) in ReadHeadings(markdown, includeLevel: static level => level is 2 or 3))
        {
            headings.Add(new KbPublicHeading(level, text, HeadingId(text, used)));
        }

        return headings;
    }

    public static string AssignHeadingIds(string? html, IReadOnlyList<KbPublicHeading> headings)
    {
        if (string.IsNullOrEmpty(html) || headings.Count == 0)
        {
            return html ?? string.Empty;
        }

        var index = 0;
        return Regex.Replace(html, @"<h([23])\b[^>]*>", match =>
        {
            if (index >= headings.Count)
            {
                return match.Value;
            }

            var id = headings[index++].Id;
            return $"<h{match.Groups[1].Value} id=\"{id}\">";
        }, RegexOptions.IgnoreCase);
    }

    public static string FormatDate(DateTime? value, string? languageCode)
    {
        if (value == null)
        {
            return string.Empty;
        }

        var time = value.Value;
        if (IsPersian(languageCode))
        {
            try
            {
                var calendar = new PersianCalendar();
                var formatted = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0:0000}/{1:00}/{2:00}",
                    calendar.GetYear(time),
                    calendar.GetMonth(time),
                    calendar.GetDayOfMonth(time));
                return LocalizeDigits(formatted, languageCode);
            }
            catch (ArgumentOutOfRangeException)
            {
                return LocalizeDigits(time.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), languageCode);
            }
        }

        return time.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    public static string FormatNumber(int value, string? languageCode)
    {
        return LocalizeDigits(value.ToString(CultureInfo.InvariantCulture), languageCode);
    }

    public static string LocalizeDigits(string? value, string? languageCode)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var digits = DigitSet(languageCode);
        if (digits == null)
        {
            return value;
        }

        var chars = value.ToCharArray();
        for (var i = 0; i < chars.Length; i++)
        {
            if (chars[i] is >= '0' and <= '9')
            {
                chars[i] = digits[chars[i] - '0'];
            }
        }

        return new string(chars);
    }

    private static string WithoutAiContext(string markdown)
    {
        var lines = markdown.Split('\n');
        var kept = new List<string>(lines.Length);
        var skipping = false;
        var skipLevel = 0;
        var inFence = false;
        foreach (var line in lines)
        {
            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal))
            {
                inFence = !inFence;
                if (!skipping)
                {
                    kept.Add(line);
                }

                continue;
            }

            if (!inFence && TryHeading(line, out var level, out var text))
            {
                if (skipping && level <= skipLevel)
                {
                    skipping = false;
                }

                if (!skipping && IsAiContextHeading(text))
                {
                    skipping = true;
                    skipLevel = level;
                    continue;
                }
            }

            if (!skipping)
            {
                kept.Add(line);
            }
        }

        return string.Join('\n', kept).Trim();
    }

    private static string DemoteBodyTitle(string markdown)
    {
        var lines = markdown.Split('\n');
        var kept = new List<string>(lines.Length);
        var removedTitle = false;
        var inFence = false;
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal))
            {
                inFence = !inFence;
                kept.Add(line);
                continue;
            }

            if (!inFence && TryHeading(line, out var level, out _) && level == 1)
            {
                if (!removedTitle)
                {
                    removedTitle = true;
                    if (i + 1 < lines.Length && lines[i + 1].Length == 0)
                    {
                        i++;
                    }

                    continue;
                }

                kept.Add("##" + line.TrimStart()[1..]);
                continue;
            }

            kept.Add(line);
        }

        return string.Join('\n', kept).Trim();
    }

    private static IEnumerable<(int Level, string Text)> ReadHeadings(
        string? markdown,
        Func<int, bool> includeLevel)
    {
        var text = (markdown ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n');
        var inFence = false;
        foreach (var line in text.Split('\n'))
        {
            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal))
            {
                inFence = !inFence;
                continue;
            }

            if (inFence || !TryHeading(line, out var level, out var heading) || !includeLevel(level))
            {
                continue;
            }

            yield return (level, heading);
        }
    }

    private static bool TryHeading(string line, out int level, out string text)
    {
        level = 0;
        text = string.Empty;
        var trimmed = line.Trim();
        if (!trimmed.StartsWith('#'))
        {
            return false;
        }

        var marks = 0;
        while (marks < trimmed.Length && trimmed[marks] == '#')
        {
            marks++;
        }

        if (marks is < 1 or > 6 || marks >= trimmed.Length || trimmed[marks] != ' ')
        {
            return false;
        }

        level = marks;
        text = trimmed[(marks + 1)..].Trim().TrimEnd('#').Trim();
        return text.Length > 0;
    }

    private static bool IsAiContextHeading(string text)
    {
        var normalized = Regex.Replace(text.Trim(), @"^[\d۰-۹٠-٩]+[\.\)\:\-–—]*\s*", string.Empty).Trim();
        foreach (var heading in AiContextHeadings)
        {
            if (string.Equals(normalized, heading, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static string HeadingId(string text, ISet<string> used)
    {
        var slug = Regex.Replace(text.Trim().ToLowerInvariant(), @"[^\p{L}\p{N}]+", "-").Trim('-');
        if (slug.Length == 0)
        {
            slug = "section";
        }

        var id = slug;
        var suffix = 2;
        while (!used.Add(id))
        {
            id = slug + "-" + suffix.ToString(CultureInfo.InvariantCulture);
            suffix++;
        }

        return id;
    }

    private static bool IsPersian(string? languageCode)
    {
        return languageCode != null
            && languageCode.StartsWith("fa", StringComparison.OrdinalIgnoreCase);
    }

    private static char[]? DigitSet(string? languageCode)
    {
        if (string.IsNullOrWhiteSpace(languageCode))
        {
            return null;
        }

        if (languageCode.StartsWith("fa", StringComparison.OrdinalIgnoreCase))
        {
            return new[] { '۰', '۱', '۲', '۳', '۴', '۵', '۶', '۷', '۸', '۹' };
        }

        if (languageCode.StartsWith("ar", StringComparison.OrdinalIgnoreCase))
        {
            return new[] { '٠', '١', '٢', '٣', '٤', '٥', '٦', '٧', '٨', '٩' };
        }

        return null;
    }
}
