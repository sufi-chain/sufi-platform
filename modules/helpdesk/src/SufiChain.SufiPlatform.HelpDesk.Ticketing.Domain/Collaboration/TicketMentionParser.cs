using System.Text.RegularExpressions;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Collaboration;

public static partial class TicketMentionParser
{
    private static readonly Regex Mention = MentionPattern();

    public static IReadOnlyList<string> Parse(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return [];
        }

        var names = new List<string>();
        foreach (Match match in Mention.Matches(body))
        {
            var name = match.Groups[1].Value;
            if (names.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            names.Add(name);
        }

        return names;
    }

    [GeneratedRegex(@"(?<![\w.])@([A-Za-z0-9._-]{2,64})", RegexOptions.CultureInvariant)]
    private static partial Regex MentionPattern();
}
