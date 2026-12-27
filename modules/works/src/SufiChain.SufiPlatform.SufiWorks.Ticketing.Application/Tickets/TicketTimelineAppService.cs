using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.Application.Services;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

/// <summary>
/// Append-only ticket event timeline query. Events are recorded by <see cref="Ticket"/>
/// transitions and engines; this service only reads them (no update/delete).
/// </summary>
public class TicketTimelineAppService : SufiApplicationService, ITicketTimelineAppService
{
    private readonly ITicketRepository _ticketRepository;

    public TicketTimelineAppService(ITicketRepository ticketRepository)
    {
        _ticketRepository = ticketRepository;
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<List<TicketEventDto>> GetListAsync(Guid ticketId, TicketEventType? type = null, CancellationToken cancellationToken = default)
    {
        var ticket = await _ticketRepository.FindAsync(ticketId, includeDetails: true, cancellationToken)
            ?? throw new BusinessException(TicketingErrorCodes.TicketNotFound).WithData("TicketId", ticketId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, ticket.ProjectId, cancellationToken: cancellationToken);

        var events = ticket.Events.OrderBy(e => e.OccurredAt).AsEnumerable();

        if (type.HasValue)
        {
            events = events.Where(e => e.EventType == type.Value);
        }

        return events.Select(e =>
        {
            var dto = new TicketEventDto
            {
                Id = e.Id,
                TicketId = e.TicketId,
                EventType = e.EventType,
                OccurredAt = e.OccurredAt,
                ActorUserId = e.ActorUserId
            };
            foreach (var extraProperty in e.ExtraProperties)
            {
                dto.ExtraProperties[extraProperty.Key] = extraProperty.Value;
            }

            return dto;
        }).ToList();
    }
}
