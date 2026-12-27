using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.ETOs;

[Serializable]
[EventName("SufiChain.SufiPlatform.SufiWorks.Ticketing.TicketStatusChanged")]
public class TicketStatusChangedEto : TicketEto
{
    public Guid PreviousWorkflowStatusId { get; set; }

    public Guid NewWorkflowStatusId { get; set; }
}
