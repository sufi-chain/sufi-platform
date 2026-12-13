namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

public class TicketTransitionOptionDto
{
    public Guid ToStatusId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string ToStatusName { get; set; } = string.Empty;

    public string Color { get; set; } = string.Empty;

    public bool RequiresScreen { get; set; }

    public bool RequireComment { get; set; }

    public Guid? FormDefinitionId { get; set; }
}
