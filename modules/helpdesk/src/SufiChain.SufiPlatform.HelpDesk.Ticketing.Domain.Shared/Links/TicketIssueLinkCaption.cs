using System.Text.Json;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Links;

public static class TicketIssueLinkCaption
{
    public static string? AsText(object? value)
    {
        switch (value)
        {
            case null:
                return null;
            case string text:
                return text;
            case JsonElement element when element.ValueKind == JsonValueKind.String:
                return element.GetString();
            case JsonElement element:
                return element.ToString();
            default:
                return value.ToString();
        }
    }

    /// <summary>
    /// Builds the timeline caption. <paramref name="localize"/> returns null when the key is missing
    /// so a custom link type can fall back to the stored name.
    /// </summary>
    public static string? Format(
        string? typeKey,
        string? direction,
        string? fallbackName,
        string? otherTicketNumber,
        Func<string, string?> localize)
    {
        if (string.IsNullOrWhiteSpace(otherTicketNumber))
        {
            return null;
        }

        string? name = null;
        if (!string.IsNullOrWhiteSpace(typeKey) && !string.IsNullOrWhiteSpace(direction))
        {
            name = localize("Ticketing:LinkType:" + typeKey.Trim() + ":" + direction.Trim());
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            name = fallbackName?.Trim();
        }

        return string.IsNullOrWhiteSpace(name)
            ? otherTicketNumber.Trim()
            : name + " " + otherTicketNumber.Trim();
    }
}
