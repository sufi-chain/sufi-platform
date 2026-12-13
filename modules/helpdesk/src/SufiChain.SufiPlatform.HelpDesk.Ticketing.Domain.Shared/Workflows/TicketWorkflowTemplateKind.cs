namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;

/// <summary>
/// Identifies a seeded workflow template. User-created workflows stay <see cref="Custom"/>.
/// </summary>
public enum TicketWorkflowTemplateKind
{
    Custom = 0,
    ServiceDesk = 1,
    ScrumKanban = 2
}
