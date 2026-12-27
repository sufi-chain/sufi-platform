using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Presence;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Agents;

/// <summary>
/// Agent presence app service backing the Agent Workspace presence toggle + heartbeat.
/// Delegates to <see cref="IPresenceService"/>; setting Online + a live heartbeat is what
/// makes <c>LeastLoadAssignmentService</c> consider the agent eligible for auto-assignment.
/// </summary>
public class AgentPresenceAppService : SufiApplicationService, IAgentPresenceAppService
{
    private readonly IPresenceService _presenceService;

    public AgentPresenceAppService(IPresenceService presenceService)
    {
        _presenceService = presenceService;
    }

    [Authorize(TicketingPermissions.ManageAgentPresence)]
    public virtual async Task<AgentPresenceDto> SetStatusAsync(SetAgentPresenceInput input)
    {
        var agentId = CurrentUser.GetId();
        await _presenceService.SetStatusAsync(agentId, input.Status);
        return await MapAsync(agentId);
    }

    [Authorize(TicketingPermissions.ManageAgentPresence)]
    public virtual async Task<AgentPresenceDto> HeartbeatAsync()
    {
        var agentId = CurrentUser.GetId();
        await _presenceService.HeartbeatAsync(agentId);
        return await MapAsync(agentId);
    }

    /// <summary>Read-only current status. Does not mutate or refresh the heartbeat.</summary>
    [Authorize(TicketingPermissions.ManageAgentPresence)]
    public virtual async Task<AgentPresenceDto> GetMyStatusAsync()
    {
        return await MapAsync(CurrentUser.GetId());
    }

    protected virtual async Task<AgentPresenceDto> MapAsync(Guid agentId)
    {
        var status = await _presenceService.GetStatusAsync(agentId);
        return new AgentPresenceDto
        {
            AgentUserId = agentId,
            Status = status,
            EffectiveStatus = status
        };
    }
}
