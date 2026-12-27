using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.PriorityRules;

public interface IPriorityRuleAppService : IApplicationService
{
    Task<PriorityRuleDto> GetAsync(Guid id);
    Task<PagedResultDto<PriorityRuleDto>> GetListAsync(GetPriorityRulesInput input);
    Task<PriorityRuleDto> CreateAsync(CreatePriorityRuleDto input);
    Task<PriorityRuleDto> UpdateAsync(Guid id, UpdatePriorityRuleDto input);
    Task DeleteAsync(Guid id);
    Task SetActiveAsync(Guid id, bool active);
}
