namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

/// <summary>
/// Finance link for a HelpDesk ticket. The invoice stores
/// <c>HelpDesk:Ticket:{ticketId}</c> as ExternalReference. A payment that names the
/// ticket directly uses <see cref="LinkedEntityType"/> plus the ticket id.
/// </summary>
public static class HelpDeskTicketInvoiceReference
{
    public const string Prefix = "HelpDesk:Ticket:";

    public const string LinkedEntityType = "HelpDesk:Ticket";

    public static string Format(Guid ticketId) => Prefix + ticketId.ToString("D");

    public static bool TryParse(string? value, out Guid ticketId)
    {
        ticketId = Guid.Empty;
        if (string.IsNullOrWhiteSpace(value) ||
            !value.StartsWith(Prefix, StringComparison.Ordinal))
        {
            return false;
        }

        var rest = value[Prefix.Length..];
        if (rest.Length == 0)
        {
            return false;
        }

        if (!Guid.TryParseExact(rest, "D", out ticketId) &&
            !Guid.TryParseExact(rest, "N", out ticketId))
        {
            ticketId = Guid.Empty;
            return false;
        }

        return ticketId != Guid.Empty;
    }
}
