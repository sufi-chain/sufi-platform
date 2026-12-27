using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.ETOs;

[Serializable]
[EventName("SufiChain.SufiPlatform.SufiWorks.Ticketing.TicketReferredToOu")]
public class TicketReferredToOuEto : TicketEto
{
    public Guid? PreviousOrganizationUnitId { get; set; }
    public Guid? TargetOrganizationUnitId { get; set; }
    public string Reason { get; set; } = string.Empty;
}
