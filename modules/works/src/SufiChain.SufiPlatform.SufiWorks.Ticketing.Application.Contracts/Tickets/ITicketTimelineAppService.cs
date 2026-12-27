using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

public interface ITicketTimelineAppService : IApplicationService
{
    Task<List<TicketEventDto>> GetListAsync(Guid ticketId, TicketEventType? type = null, CancellationToken cancellationToken = default);
}
