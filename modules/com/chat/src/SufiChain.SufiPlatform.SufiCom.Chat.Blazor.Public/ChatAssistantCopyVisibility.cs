using System.Text.RegularExpressions;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public;

/// <summary>
/// Copy is for reusable assistant output (markdown structure or code), not greetings.
/// </summary>
public static class ChatAssistantCopyVisibility
{
    private static readonly Regex OrderedList = new(@"^\d+[.)]\s+\S", RegexOptions.Compiled);
    private static readonly Regex InlineCode = new(@"`[^`\n]+`", RegexOptions.Compiled);
    private static readonly Regex MarkdownLink = new(@"\[[^\]]+\]\([^)]+\)", RegexOptions.Compiled);

    public static bool ShouldShowCopy(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return false;
        }

        var text = body.Replace("\r\n", "\n", StringComparison.Ordinal);
        if (text.Contains("```", StringComparison.Ordinal) ||
            text.Contains("~~~", StringComparison.Ordinal))
        {
            return true;
        }

        foreach (var rawLine in text.Split('\n'))
        {
            var trimmed = rawLine.Trim();
            if (trimmed.Length == 0)
            {
                continue;
            }

            if (trimmed.StartsWith("#", StringComparison.Ordinal) ||
                trimmed.StartsWith(">", StringComparison.Ordinal) ||
                trimmed.StartsWith("- ", StringComparison.Ordinal) ||
                trimmed.StartsWith("* ", StringComparison.Ordinal) ||
                trimmed.StartsWith("+ ", StringComparison.Ordinal) ||
                OrderedList.IsMatch(trimmed))
            {
                return true;
            }

            if (trimmed.StartsWith('|') && trimmed.Contains('|', StringComparison.Ordinal) &&
                trimmed.IndexOf('|', 1) >= 0)
            {
                return true;
            }

            if (rawLine.StartsWith("    ", StringComparison.Ordinal) && trimmed.Length > 0)
            {
                return true;
            }
        }

        return InlineCode.IsMatch(text) || MarkdownLink.IsMatch(text);
    }
}
