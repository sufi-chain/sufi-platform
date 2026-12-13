using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.ETOs;

[Serializable]
[EventName("SufiChain.SufiPlatform.HelpDesk.Ticketing.SlaBreached")]
public class SlaBreachedEto : TicketEto
{
    public bool ResponseBreached { get; set; }
    public bool ResolutionBreached { get; set; }
    public DateTime? ResponseDueAt { get; set; }
    public DateTime? ResolutionDueAt { get; set; }
}
