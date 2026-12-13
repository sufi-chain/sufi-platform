using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.ETOs;

[Serializable]
[EventName("SufiChain.SufiPlatform.HelpDesk.Ticketing.TicketReplied")]
public class TicketRepliedEto : TicketEto
{
    public Guid CommentId { get; set; }
    public Guid? AuthorUserId { get; set; }
    public bool IsPublicReply { get; set; }
}
