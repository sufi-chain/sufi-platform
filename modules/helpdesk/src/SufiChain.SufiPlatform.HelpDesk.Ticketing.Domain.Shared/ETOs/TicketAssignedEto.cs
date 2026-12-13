using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.ETOs;

[Serializable]
[EventName("SufiChain.SufiPlatform.HelpDesk.Ticketing.TicketAssigned")]
public class TicketAssignedEto : TicketEto
{
    public Guid? PreviousAssigneeId { get; set; }
    public Guid? WorkQueueId { get; set; }
}
