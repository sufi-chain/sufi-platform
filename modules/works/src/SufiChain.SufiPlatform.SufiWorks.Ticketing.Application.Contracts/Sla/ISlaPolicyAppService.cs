using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Sla;

public interface ISlaPolicyAppService : IApplicationService
{
    Task<SlaPolicyDto> GetAsync(Guid id);
    Task<PagedResultDto<SlaPolicyDto>> GetListAsync(GetSlaPoliciesInput input);
    Task<SlaPolicyDto> CreateAsync(CreateSlaPolicyDto input);
    Task<SlaPolicyDto> UpdateAsync(Guid id, UpdateSlaPolicyDto input);
    Task DeleteAsync(Guid id);
    Task SetActiveAsync(Guid id, bool active);
    Task<SlaPolicyDto> SetTargetAsync(Guid id, SlaTargetInputDto target);
    Task<SlaPolicyDto> RemoveTargetAsync(Guid id, TicketPriority priority);
}
