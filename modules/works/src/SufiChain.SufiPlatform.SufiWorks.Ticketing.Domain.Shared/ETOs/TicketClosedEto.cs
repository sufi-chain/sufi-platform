using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.ETOs;

[Serializable]
[EventName("SufiChain.SufiPlatform.SufiWorks.Ticketing.TicketClosed")]
public class TicketClosedEto : TicketEto
{
    public Guid? ClosedByUserId { get; set; }
}
