using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.ETOs;

[Serializable]
[EventName("SufiWorks.Ticketing.KbDraftReady")]
public class TicketKbDraftReadyEto : SufiIntegrationEto
{
    public Guid TicketId { get; set; }
    public Guid? ArticleId { get; set; }
    public string DraftText { get; set; } = string.Empty;
}
