using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.ETOs;

[Serializable]
[EventName("SufiChain.SufiPlatform.HelpDesk.Ticketing.TicketStatusChanged")]
public class TicketStatusChangedEto : TicketEto
{
    public Guid PreviousWorkflowStatusId { get; set; }

    public Guid NewWorkflowStatusId { get; set; }
}
