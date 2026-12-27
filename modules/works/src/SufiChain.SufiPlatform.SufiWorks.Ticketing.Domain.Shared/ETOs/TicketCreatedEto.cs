using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.ETOs;

[Serializable]
[EventName("SufiChain.SufiPlatform.SufiWorks.Ticketing.TicketCreated")]
public class TicketCreatedEto : TicketEto
{
    public string Subject { get; set; } = string.Empty;
    public Guid? PrimaryChatSessionId { get; set; }
}
