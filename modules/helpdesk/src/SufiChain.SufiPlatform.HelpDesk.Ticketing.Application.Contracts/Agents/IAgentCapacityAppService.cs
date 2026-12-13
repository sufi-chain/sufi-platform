using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Agents;

/// <summary>
/// Per-agent open-ticket capacity. Claim still uses <c>IPresenceService.HasCapacityAsync</c>.
/// Editing the limit is an admin action. An agent can read their own open count and limit.
/// </summary>
public interface IAgentCapacityAppService : IApplicationService
{
    Task<AgentCapacityDto> GetMineAsync();

    Task<List<AgentCapacityDto>> GetListAsync();

    Task<AgentCapacityDto> SetAsync(SetAgentCapacityInput input);
}
