using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.ETOs;

[Serializable]
[EventName("SufiChain.SufiPlatform.SufiWorks.Ticketing.TicketAssigned")]
public class TicketAssignedEto : TicketEto
{
    public Guid? PreviousAssigneeId { get; set; }
    public Guid? WorkQueueId { get; set; }
}
