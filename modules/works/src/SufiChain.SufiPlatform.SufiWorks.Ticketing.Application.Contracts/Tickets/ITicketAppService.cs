using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

public interface ITicketAppService : IApplicationService
{
    Task<TicketDto> GetAsync(Guid id);
    Task<PagedResultDto<TicketListDto>> GetListAsync(GetTicketsInput input);

    /// <summary>
    /// Projects the caller may filter the ticket list by. All tenant projects when the
    /// caller is unrestricted, otherwise only granted projects. Never a project outside the scope.
    /// </summary>
    Task<TicketProjectFilterOptionsDto> GetProjectFilterOptionsAsync();

    /// <summary>
    /// Tickets routed to the current agent's team (organization units) but not yet claimed,
    /// for the Agent Workspace team queue. Excludes terminal statuses.
    /// </summary>
    Task<PagedResultDto<TicketListDto>> GetTeamQueueAsync(GetTeamQueueInput input);

    Task<TicketDto> CreateAsync(CreateTicketInput input);
    Task<TicketDto> CreateTicketFromChatAsync(CreateTicketFromChatInput input);
    Task<TicketDto> UpdateAsync(Guid id, UpdateTicketInput input);

    Task<TicketDto> SetRequesterAsync(Guid id, Guid? requesterUserId);
    Task DeleteAsync(Guid id);

    // State transitions
    Task<TicketDto> StartAsync(Guid id);
    Task<TicketDto> MarkWaitingAsync(Guid id, Guid waitingStatusId);
    Task<TicketDto> TransitionAsync(Guid id, Guid toStatusId);
    Task<TicketDto> SubmitTransitionAsync(Guid id, Collaboration.SubmitTicketTransitionInput input);
    Task<Collaboration.TicketTransitionScreenDto> GetTransitionScreenAsync(Guid id, Guid toStatusId);
    Task<List<TicketTransitionOptionDto>> GetAvailableTransitionsAsync(Guid id);
    Task<TicketDto> ResumeAsync(Guid id);
    Task<TicketDto> ResolveAsync(Guid id, ResolveTicketInput input);
    Task<TicketDto> ReopenAsync(Guid id);
    Task<TicketDto> CloseAsync(Guid id);
    Task<TicketDto> CancelAsync(Guid id);

    // Assignment / routing / priority
    Task<TicketDto> AssignAsync(Guid id, Guid agentId);
    Task<TicketDto> ClaimAsync(Guid id);
    Task<TicketDto> ReassignAsync(Guid id, Guid agentId);

    /// <summary>
    /// Active project agents the caller may assign, excluding the current assignee.
    /// Empty when the ticket status does not allow assignment or nobody else is eligible.
    /// </summary>
    Task<List<TicketAgentOptionDto>> GetAssignmentCandidatesAsync(Guid id);

    /// <summary>Active users the caller may set as the assignee while creating a ticket.</summary>
    Task<List<TicketAgentOptionDto>> GetCreateAssigneeOptionsAsync();

    Task<TicketDto> ReferToOrganizationUnitAsync(Guid id, ReferToOuInput input);
    Task<TicketDto> SetPriorityAsync(Guid id, TicketPriority priority);
}
