using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.ETOs;

[Serializable]
[EventName("SufiChain.SufiPlatform.SufiWorks.Ticketing.TicketEscalated")]
public class TicketEscalatedEto : TicketEto
{
    public int EscalationTier { get; set; }
    public Guid? PreviousAssigneeId { get; set; }
    public Guid? NewAssigneeId { get; set; }
    public string Reason { get; set; } = string.Empty;
}
