namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Ai;

public sealed class TicketAiHooshvareSelection
{
    public Guid HooshvareId { get; init; }

    public string? UnavailableReasonCode { get; init; }

    public bool IsReady => HooshvareId != Guid.Empty && string.IsNullOrWhiteSpace(UnavailableReasonCode);

    public static TicketAiHooshvareSelection Ready(Guid hooshvareId) =>
        new() { HooshvareId = hooshvareId };

    public static TicketAiHooshvareSelection Unavailable(string reasonCode) =>
        new() { UnavailableReasonCode = reasonCode };
}
