using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Routing;

public interface IWorkQueueAppService : IApplicationService
{
    Task<WorkQueueDto> GetAsync(Guid id);
    Task<PagedResultDto<WorkQueueDto>> GetListAsync(GetWorkQueuesInput input);
    Task<WorkQueueDto> CreateAsync(CreateWorkQueueDto input);
    Task<WorkQueueDto> UpdateAsync(Guid id, UpdateWorkQueueDto input);
    Task DeleteAsync(Guid id);
    Task SetActiveAsync(Guid id, bool active);
}
