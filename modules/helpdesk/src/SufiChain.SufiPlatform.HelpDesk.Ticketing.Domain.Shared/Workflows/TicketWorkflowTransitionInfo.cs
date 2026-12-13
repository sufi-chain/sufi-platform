namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;

/// <summary>
/// Status change passed to automation. Flags replace the removed <c>TicketStatus</c> enum.
/// </summary>
public class TicketWorkflowTransitionInfo
{
    public Guid FromStatusId { get; set; }

    public Guid ToStatusId { get; set; }

    public bool FromPausesSla { get; set; }

    public bool ToPausesSla { get; set; }

    public bool ToStopsSla { get; set; }

    public bool ToIsFinal { get; set; }

    public string ToKey { get; set; } = string.Empty;
}
