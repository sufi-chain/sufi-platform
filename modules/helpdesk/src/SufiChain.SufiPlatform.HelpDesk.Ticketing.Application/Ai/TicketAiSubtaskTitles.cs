using System.Text.RegularExpressions;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Ai;

public static class TicketAiSubtaskTitles
{
    private static readonly Regex Numbered = new(@"^\d+[\).\]]\s*", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static List<string> Parse(string? draft)
    {
        if (string.IsNullOrWhiteSpace(draft))
        {
            return [];
        }

        return draft
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(line => line.Trim().TrimStart('-', '*', '•').Trim())
            .Select(line => Numbered.Replace(line, string.Empty).Trim())
            .Where(line => line.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(20)
            .ToList();
    }
}
