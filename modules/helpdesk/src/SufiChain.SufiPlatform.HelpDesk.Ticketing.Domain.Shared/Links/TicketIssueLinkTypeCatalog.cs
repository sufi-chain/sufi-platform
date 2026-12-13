namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Links;

public readonly record struct TicketIssueLinkTypeSeed(string Key, string OutwardName, string InwardName, bool IsSymmetric);

/// <summary>
/// Seeded link types. Display names here are the English fallback. The UI localizes system keys.
/// </summary>
public static class TicketIssueLinkTypeCatalog
{
    public static readonly TicketIssueLinkTypeSeed[] SystemTypes =
    [
        new(TicketIssueLinkTypeKeys.Duplicates, "duplicates", "is duplicated by", false),
        new(TicketIssueLinkTypeKeys.Relates, "relates to", "relates to", true),
        new(TicketIssueLinkTypeKeys.Blocks, "blocks", "is blocked by", false)
    ];
}
