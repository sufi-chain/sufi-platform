using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Routing;

public interface IRoutingRuleAppService : IApplicationService
{
    Task<RoutingRuleDto> GetAsync(Guid id);
    Task<PagedResultDto<RoutingRuleDto>> GetListAsync(GetRoutingRulesInput input);
    Task<RoutingRuleDto> CreateAsync(CreateRoutingRuleDto input);
    Task<RoutingRuleDto> UpdateAsync(Guid id, UpdateRoutingRuleDto input);
    Task DeleteAsync(Guid id);
    Task SetActiveAsync(Guid id, bool active);
}
