using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.ETOs;

[Serializable]
[EventName("SufiChain.SufiPlatform.HelpDesk.Ticketing.TicketResolved")]
public class TicketResolvedEto : TicketEto
{
    public Guid? ResolverUserId { get; set; }
    public string ResolutionNote { get; set; } = string.Empty;
}
