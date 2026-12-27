using SufiChain.SufiPlatform.SufiWorks.Ticketing.Agents;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.Timing;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Presence;

/// <summary>
/// Default presence service backed by <see cref="AgentStatus"/> + <see cref="AgentCapacity"/>
/// tables and the ticket repository for open-load. Eligibility = Online + under capacity.
/// </summary>
public class DefaultPresenceService : IPresenceService, ITransientDependency
{
    private readonly IAgentStatusRepository _statusRepository;
    private readonly IAgentCapacityRepository _capacityRepository;
    private readonly ITicketRepository _ticketRepository;
    private readonly IOuMemberResolver _ouMemberResolver;
    private readonly IGuidGenerator _guidGenerator;
    private readonly IClock _clock;

    public DefaultPresenceService(
        IAgentStatusRepository statusRepository,
        IAgentCapacityRepository capacityRepository,
        ITicketRepository ticketRepository,
        IOuMemberResolver ouMemberResolver,
        IGuidGenerator guidGenerator,
        IClock clock)
    {
        _statusRepository = statusRepository;
        _capacityRepository = capacityRepository;
        _ticketRepository = ticketRepository;
        _ouMemberResolver = ouMemberResolver;
        _guidGenerator = guidGenerator;
        _clock = clock;
    }

    public virtual async Task SetStatusAsync(Guid userId, AgentPresenceStatus status, CancellationToken cancellationToken = default)
    {
        var entity = await _statusRepository.FindByUserAsync(userId, cancellationToken: cancellationToken);
        if (entity == null)
        {
            entity = new AgentStatus(_guidGenerator.Create(), userId, null);
            entity.SetStatus(status, _clock.Now);
            await _statusRepository.InsertAsync(entity, cancellationToken: cancellationToken);
            return;
        }

        entity.SetStatus(status, _clock.Now);
        await _statusRepository.UpdateAsync(entity, cancellationToken: cancellationToken);
    }

    public virtual async Task HeartbeatAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var entity = await _statusRepository.FindByUserAsync(userId, cancellationToken: cancellationToken);
        if (entity == null)
        {
            entity = new AgentStatus(_guidGenerator.Create(), userId, null);
            entity.Heartbeat(_clock.Now);
            await _statusRepository.InsertAsync(entity, cancellationToken: cancellationToken);
            return;
        }

        entity.Heartbeat(_clock.Now);
        await _statusRepository.UpdateAsync(entity, cancellationToken: cancellationToken);
    }

    public virtual async Task<AgentPresenceStatus> GetStatusAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var entity = await _statusRepository.FindByUserAsync(userId, cancellationToken: cancellationToken);
        return entity?.EffectiveStatus(_clock.Now) ?? AgentPresenceStatus.Offline;
    }

    public virtual async Task<bool> IsEligibleAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (await GetStatusAsync(userId, cancellationToken) != AgentPresenceStatus.Online)
        {
            return false;
        }

        return await HasCapacityAsync(userId, cancellationToken);
    }

    public virtual async Task<bool> HasCapacityAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var capacity = await GetCapacityAsync(userId, cancellationToken);
        var openCount = await _ticketRepository.GetOpenCountByAgentAsync(userId, cancellationToken);
        return openCount < capacity;
    }

    public virtual async Task<List<Guid>> GetEligibleAgentIdsAsync(Guid? organizationUnitId, CancellationToken cancellationToken = default)
    {
        var members = await _ouMemberResolver.GetMemberUserIdsAsync(organizationUnitId, cancellationToken: cancellationToken);
        var eligible = new List<Guid>();

        foreach (var userId in members)
        {
            if (await IsEligibleAsync(userId, cancellationToken))
            {
                eligible.Add(userId);
            }
        }

        return eligible;
    }

    protected virtual async Task<int> GetCapacityAsync(Guid userId, CancellationToken cancellationToken)
    {
        var overrideCapacity = await _capacityRepository.FindByUserAsync(userId, cancellationToken: cancellationToken);
        return overrideCapacity?.MaxOpenTickets ?? TicketingConsts.DefaultAgentCapacity;
    }
}
