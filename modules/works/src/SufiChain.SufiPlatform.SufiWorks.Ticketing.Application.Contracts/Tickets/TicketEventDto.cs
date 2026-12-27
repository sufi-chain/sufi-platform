using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

public class TicketEventDto : ExtensibleEntityDto<Guid>
{
    public Guid TicketId { get; set; }
    public TicketEventType EventType { get; set; }
    public DateTime OccurredAt { get; set; }
    public Guid? ActorUserId { get; set; }
}
