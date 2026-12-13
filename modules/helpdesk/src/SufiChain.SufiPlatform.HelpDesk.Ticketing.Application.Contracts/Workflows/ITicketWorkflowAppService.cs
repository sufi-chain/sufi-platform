using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;

public interface ITicketWorkflowAppService : IApplicationService
{
    Task<List<TicketWorkflowDto>> GetListAsync();

    Task<TicketWorkflowDto> GetAsync(Guid id);

    Task<List<TicketWorkflowStatusOptionDto>> GetStatusOptionsAsync();

    Task<TicketWorkflowDto> CreateAsync(SaveTicketWorkflowInput input);

    Task<TicketWorkflowDto> UpdateAsync(Guid id, SaveTicketWorkflowInput input);

    Task DeleteAsync(Guid id);

    Task<TicketWorkflowDto> AddStatusAsync(Guid workflowId, SaveTicketWorkflowStatusInput input);

    Task<TicketWorkflowDto> UpdateStatusAsync(Guid workflowId, Guid statusId, SaveTicketWorkflowStatusInput input);

    Task<TicketWorkflowDto> DeleteStatusAsync(Guid workflowId, Guid statusId, MoveTicketsFromStatusInput? move = null);

    Task<TicketWorkflowDto> AddTransitionAsync(Guid workflowId, SaveTicketWorkflowTransitionInput input);

    Task<TicketWorkflowDto> UpdateTransitionScreenAsync(Guid workflowId, Guid transitionId, SaveTicketWorkflowTransitionInput input);

    Task<List<TicketTransitionFormOptionDto>> GetPublishedFormsAsync();

    Task<TicketWorkflowDto> DeleteTransitionAsync(Guid workflowId, Guid transitionId);

    Task<TicketWorkflowDto> CopyToProjectAsync(Guid workflowId, CopyTicketWorkflowToProjectInput input);
}
