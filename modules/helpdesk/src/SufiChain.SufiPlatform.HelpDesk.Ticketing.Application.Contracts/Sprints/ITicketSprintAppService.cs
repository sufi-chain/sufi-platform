using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;

public interface ITicketSprintAppService : IApplicationService
{
    Task<TicketSprintBoardDto> GetBoardAsync(GetSprintBoardInput input);

    Task<List<TicketSprintDto>> GetOpenListAsync(Guid projectId);

    Task<List<TicketEpicProgressDto>> GetEpicProgressAsync(Guid projectId);

    Task<TicketSprintDto> CreateAsync(SaveTicketSprintInput input);

    Task<TicketSprintDto> UpdateAsync(Guid id, SaveTicketSprintInput input);

    Task DeleteAsync(Guid id);

    Task<TicketSprintDto> StartAsync(Guid id);

    Task<TicketSprintDto> CompleteAsync(Guid id, CompleteTicketSprintInput input);

    Task AddTicketsAsync(Guid sprintId, SprintTicketIdsInput input);

    Task RemoveTicketsAsync(Guid sprintId, SprintTicketIdsInput input);

    Task SetEstimateAsync(Guid ticketId, SetTicketEstimateInput input);
}
