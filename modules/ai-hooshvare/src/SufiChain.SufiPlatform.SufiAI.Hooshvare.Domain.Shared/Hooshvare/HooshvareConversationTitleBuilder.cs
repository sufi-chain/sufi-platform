using System.Text.RegularExpressions;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// Builds a chat-session title from the first user message and first assistant reply.
/// </summary>
public static class HooshvareConversationTitleBuilder
{
    private static readonly Regex Whitespace = new(@"\s+", RegexOptions.Compiled);

    public static string Build(
        string? userMessage,
        string? assistantMessage,
        int maxLength = HooshvareConsts.MaxDisplayNameLength)
    {
        if (maxLength < 8)
        {
            maxLength = 8;
        }

        var user = NormalizeSnippet(userMessage);
        var assistant = NormalizeSnippet(assistantMessage);

        if (string.IsNullOrWhiteSpace(user) && string.IsNullOrWhiteSpace(assistant))
        {
            return string.Empty;
        }

        if (string.IsNullOrWhiteSpace(user))
        {
            return Truncate(assistant, maxLength);
        }

        if (string.IsNullOrWhiteSpace(assistant))
        {
            return Truncate(user, maxLength);
        }

        var separator = " — ";
        var assistantBudget = Math.Max(16, maxLength / 3);
        var assistantPart = Truncate(assistant, assistantBudget);
        var userBudget = maxLength - separator.Length - assistantPart.Length;
        if (userBudget < 16)
        {
            return Truncate(user, maxLength);
        }

        return Truncate(user, userBudget) + separator + assistantPart;
    }

    public static string BuildShort(string? userMessage, int maxLength = 48)
    {
        if (maxLength < 8)
        {
            maxLength = 8;
        }

        return Truncate(NormalizeSnippet(userMessage), maxLength);
    }

    private static string NormalizeSnippet(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var normalized = text.Replace("\r\n", "\n").Replace('\r', '\n');
        var firstLine = normalized
            .Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Trim())
            .FirstOrDefault(line => line.Length > 0)
            ?? string.Empty;

        return Whitespace.Replace(firstLine, " ").Trim();
    }

    private static string Truncate(string value, int maxLength)
    {
        if (value.Length <= maxLength)
        {
            return value;
        }

        if (maxLength <= 1)
        {
            return value[..maxLength];
        }

        return value[..(maxLength - 1)].TrimEnd() + "…";
    }
}
