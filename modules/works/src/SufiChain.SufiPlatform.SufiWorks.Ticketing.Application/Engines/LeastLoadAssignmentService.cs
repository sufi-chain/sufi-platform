using SufiChain.SufiPlatform.SufiWorks.Ticketing.Engines;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Presence;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Engines;

/// <summary>
/// MVP assignment engine. Picks the eligible agent with the least open ticket load
/// within the ticket's OU. Eligibility (Online + under capacity) is delegated to
/// <see cref="IPresenceService"/>. When no Ticketing-Online agent is eligible, the
/// engine falls back to agents effectively online in another channel (e.g. LiveChat)
/// via <see cref="IChannelPresenceResolver"/>, still under the same capacity constraint.
/// Only when neither channel has an eligible agent does the ticket remain in the queue
/// for manual claim. Replaces <c>NullAssignmentService</c>.
/// </summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IAssignmentService))]
public class LeastLoadAssignmentService : IAssignmentService, ITransientDependency
{
    private readonly IPresenceService _presenceService;
    private readonly ITicketRepository _ticketRepository;
    private readonly IOuMemberResolver _ouMemberResolver;
    private readonly IChannelPresenceResolver _channelPresenceResolver;

    public LeastLoadAssignmentService(
        IPresenceService presenceService,
        ITicketRepository ticketRepository,
        IOuMemberResolver ouMemberResolver,
        IChannelPresenceResolver channelPresenceResolver)
    {
        _presenceService = presenceService;
        _ticketRepository = ticketRepository;
        _ouMemberResolver = ouMemberResolver;
        _channelPresenceResolver = channelPresenceResolver;
    }

    public virtual async Task<AssignmentResult> TryAssignAsync(TicketAssignmentContext context, CancellationToken cancellationToken = default)
    {
        if (context.OrganizationUnitId == null)
        {
            return new AssignmentResult { Reason = "Ticket is not routed to a team" };
        }

        if (context.PreferredAgentId != null && await _presenceService.IsEligibleAsync(context.PreferredAgentId.Value, cancellationToken))
        {
            return new AssignmentResult { Assigned = true, AgentId = context.PreferredAgentId, Reason = "Preferred agent eligible" };
        }

        var eligible = await _presenceService.GetEligibleAgentIdsAsync(context.OrganizationUnitId, cancellationToken);
        var reason = "Least open-load eligible agent";

        if (eligible.Count == 0)
        {
            eligible = await GetCrossChannelEligibleAsync(context.OrganizationUnitId.Value, cancellationToken);
            if (eligible.Count == 0)
            {
                return new AssignmentResult { Reason = "No eligible agent available" };
            }

            reason = "Least open-load eligible agent (cross-channel online)";
        }

        var leastLoad = await SelectLeastLoadAsync(eligible, cancellationToken);
        return new AssignmentResult
        {
            Assigned = true,
            AgentId = leastLoad,
            Reason = reason
        };
    }

    /// <summary>
    /// Fallback when no agent is Online in Ticketing: resolves OU members and treats
    /// those effectively online in another channel (e.g. LiveChat) as candidates,
    /// keeping the same capacity constraint as direct assignment.
    /// </summary>
    protected virtual async Task<List<Guid>> GetCrossChannelEligibleAsync(Guid organizationUnitId, CancellationToken cancellationToken)
    {
        var members = await _ouMemberResolver.GetMemberUserIdsAsync(organizationUnitId, cancellationToken: cancellationToken);
        if (members.Count == 0)
        {
            return [];
        }

        var online = await _channelPresenceResolver.GetOnlineUserIdsAsync(members, cancellationToken);
        if (online.Count == 0)
        {
            return [];
        }

        var eligible = new List<Guid>();
        foreach (var userId in online)
        {
            if (await _presenceService.HasCapacityAsync(userId, cancellationToken))
            {
                eligible.Add(userId);
            }
        }

        return eligible;
    }

    protected virtual async Task<Guid> SelectLeastLoadAsync(List<Guid> eligibleAgentIds, CancellationToken cancellationToken)
    {
        var loads = new Dictionary<Guid, int>();
        foreach (var agentId in eligibleAgentIds)
        {
            loads[agentId] = await _ticketRepository.GetOpenCountByAgentAsync(agentId, cancellationToken);
        }

        return loads.OrderBy(x => x.Value).ThenBy(x => x.Key).First().Key;
    }
}
