using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Email;

public static class TicketAgentEmailReply
{
    public static bool ShouldSend(TicketChannelOrigin origin, bool isInternalNote) =>
        !isInternalNote && origin == TicketChannelOrigin.Email;

    public static string? CustomerAddress(string? requesterContact)
    {
        if (string.IsNullOrWhiteSpace(requesterContact))
        {
            return null;
        }

        var start = requesterContact.LastIndexOf('<');
        var end = requesterContact.LastIndexOf('>');
        if (start >= 0 && end > start)
        {
            var inside = requesterContact[(start + 1)..end].Trim();
            return inside.Contains('@') ? inside : null;
        }

        var trimmed = requesterContact.Trim();
        return trimmed.Contains('@') ? trimmed : null;
    }

    public static string Subject(string? ticketSubject)
    {
        var title = string.IsNullOrWhiteSpace(ticketSubject) ? "Support request" : ticketSubject.Trim();
        return title.StartsWith("Re:", StringComparison.OrdinalIgnoreCase) ? title : "Re: " + title;
    }

    public static string? LastMessageId(string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored))
        {
            return null;
        }

        var parts = stored.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 0 ? null : parts[^1];
    }
}
