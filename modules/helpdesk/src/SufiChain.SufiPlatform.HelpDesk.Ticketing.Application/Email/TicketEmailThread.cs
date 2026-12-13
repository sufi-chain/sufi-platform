namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Email;

/// <summary>
/// Message-Ids stored on a ticket so a later reply appends instead of opening a second ticket.
/// </summary>
public static class TicketEmailThread
{
    public const string MessageIdsKey = "ticket.email.messageIds";

    public static IReadOnlyList<string> LookupIds(string? messageId, string? inReplyTo, string? references)
    {
        var ids = new List<string>();
        Add(ids, messageId);
        Add(ids, inReplyTo);
        if (!string.IsNullOrWhiteSpace(references))
        {
            foreach (var token in references.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                Add(ids, token);
            }
        }

        return ids;
    }

    public static bool SharesAny(string? stored, IReadOnlyList<string> lookupIds)
    {
        if (string.IsNullOrWhiteSpace(stored) || lookupIds.Count == 0)
        {
            return false;
        }

        var known = stored.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return lookupIds.Any(id => known.Contains(id, StringComparer.Ordinal));
    }

    public static bool ContainsMessage(string? stored, string? messageId)
    {
        var normalized = Normalize(messageId);
        return !string.IsNullOrEmpty(normalized) && SharesAny(stored, new[] { normalized });
    }

    public static string Append(string? stored, string? messageId)
    {
        var ids = string.IsNullOrWhiteSpace(stored)
            ? new List<string>()
            : stored.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
        Add(ids, messageId);
        return string.Join(' ', ids);
    }

    public static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var normalized = value.Trim();
        if (normalized.StartsWith('<') && normalized.EndsWith('>'))
        {
            normalized = normalized[1..^1];
        }

        return normalized;
    }

    private static void Add(List<string> ids, string? value)
    {
        var normalized = Normalize(value);
        if (normalized.Length == 0 || ids.Contains(normalized, StringComparer.Ordinal))
        {
            return;
        }

        ids.Add(normalized);
    }
}
