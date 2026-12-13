using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.ETOs;

[Serializable]
[EventName("SufiChain.SufiPlatform.HelpDesk.Ticketing.TicketCreated")]
public class TicketCreatedEto : TicketEto
{
    public string Subject { get; set; } = string.Empty;
    public Guid? PrimaryChatSessionId { get; set; }
}
