using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Agents;

/// <summary>
/// Agent presence: set status / heartbeat for the current user. Backs the
/// Ticketing <c>IPresenceService</c> so <c>LeastLoadAssignmentService</c>
/// can find an eligible (Online + under-capacity) agent for auto-assignment.
/// </summary>
public interface IAgentPresenceAppService : IApplicationService
{
    Task<AgentPresenceDto> SetStatusAsync(SetAgentPresenceInput input);
    Task<AgentPresenceDto> HeartbeatAsync();
    Task<AgentPresenceDto> GetMyStatusAsync();
}
