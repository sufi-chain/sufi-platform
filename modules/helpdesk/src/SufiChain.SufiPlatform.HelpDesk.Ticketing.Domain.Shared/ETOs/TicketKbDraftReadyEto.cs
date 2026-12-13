using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.ETOs;

[Serializable]
[EventName("SufiHelpDesk.Ticketing.KbDraftReady")]
public class TicketKbDraftReadyEto : SufiIntegrationEto
{
    public Guid TicketId { get; set; }
    public Guid? ArticleId { get; set; }
    public string DraftText { get; set; } = string.Empty;
}
