using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.ETOs;

[Serializable]
[EventName("SufiChain.SufiPlatform.SufiWorks.Ticketing.SlaAtRisk")]
public class SlaAtRiskEto : TicketEto
{
    public DateTime? ResponseDueAt { get; set; }
    public DateTime? ResolutionDueAt { get; set; }
}
