using SufiChain.SufiPlatform.SufiWorks.Ticketing.Agents;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Presence;

/// <summary>
/// Presence/availability infrastructure, owned by Ticketing (Chat has no presence).
/// Assignment queries this; it does not own assignment. Online + under-capacity = eligible.
/// </summary>
public interface IPresenceService
{
    Task SetStatusAsync(Guid userId, AgentPresenceStatus status, CancellationToken cancellationToken = default);

    Task HeartbeatAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<AgentPresenceStatus> GetStatusAsync(Guid userId, CancellationToken cancellationToken = default);

   Task<bool> IsEligibleAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Capacity-only check (open load below configured capacity) without requiring an Online presence.
    /// Used by manual claim, where the acting agent is authenticated and actively requesting the ticket.
    /// </summary>
    Task<bool> HasCapacityAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<List<Guid>> GetEligibleAgentIdsAsync(Guid? organizationUnitId, CancellationToken cancellationToken = default);
}
