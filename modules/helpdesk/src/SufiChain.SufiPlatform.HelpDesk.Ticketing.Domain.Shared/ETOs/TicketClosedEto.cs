using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.ETOs;

[Serializable]
[EventName("SufiChain.SufiPlatform.HelpDesk.Ticketing.TicketClosed")]
public class TicketClosedEto : TicketEto
{
    public Guid? ClosedByUserId { get; set; }
}
