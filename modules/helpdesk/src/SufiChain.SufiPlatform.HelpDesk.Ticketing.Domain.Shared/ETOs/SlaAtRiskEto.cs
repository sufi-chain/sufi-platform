using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.ETOs;

[Serializable]
[EventName("SufiChain.SufiPlatform.HelpDesk.Ticketing.SlaAtRisk")]
public class SlaAtRiskEto : TicketEto
{
    public DateTime? ResponseDueAt { get; set; }
    public DateTime? ResolutionDueAt { get; set; }
}
