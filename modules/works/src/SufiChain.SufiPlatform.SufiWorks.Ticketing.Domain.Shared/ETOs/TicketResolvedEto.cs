using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.ETOs;

[Serializable]
[EventName("SufiChain.SufiPlatform.SufiWorks.Ticketing.TicketResolved")]
public class TicketResolvedEto : TicketEto
{
    public Guid? ResolverUserId { get; set; }
    public string ResolutionNote { get; set; } = string.Empty;
}
