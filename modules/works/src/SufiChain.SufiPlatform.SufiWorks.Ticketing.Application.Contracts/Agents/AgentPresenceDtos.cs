using SufiChain.SufiPlatform.SufiWorks.Ticketing.Agents;
using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Agents;

public class AgentPresenceDto
{
    public Guid AgentUserId { get; set; }
    /// <summary>Effective status treating a stale heartbeat as Offline.</summary>
    public AgentPresenceStatus EffectiveStatus { get; set; }
    public AgentPresenceStatus Status { get; set; }
    public DateTime LastHeartbeatAt { get; set; }
}

public class SetAgentPresenceInput
{
    public AgentPresenceStatus Status { get; set; }
}



