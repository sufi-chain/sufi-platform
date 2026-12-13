using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.ETOs;

/// <summary>
/// Published when auto-assignment could not find an eligible agent for a routed ticket.
/// Feeds the escalation engine (Phase 9) and reporting.
/// </summary>
[Serializable]
[EventName("SufiChain.SufiPlatform.HelpDesk.Ticketing.AgentUnavailable")]
public class AgentUnavailableEto : SufiIntegrationEto
{
    public Guid TicketId { get; set; }
    public Guid? OrganizationUnitId { get; set; }
    public Guid? WorkQueueId { get; set; }
    public string Reason { get; set; } = string.Empty;
}
