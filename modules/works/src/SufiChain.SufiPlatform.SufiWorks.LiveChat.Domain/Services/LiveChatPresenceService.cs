using SufiChain.SufiPlatform.SufiWorks.LiveChat.Presence;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Repositories;
using Volo.Abp.Domain.Services;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Services;

/// <summary>
/// Operator presence facade. Idempotently upserts presence, applies heartbeats, and
/// returns only effectively-online operators (stale heartbeats treated Offline).
/// </summary>
public class LiveChatPresenceService : DomainService
{
    private readonly IOperatorPresenceRepository _presenceRepository;

    public LiveChatPresenceService(IOperatorPresenceRepository presenceRepository)
    {
        _presenceRepository = presenceRepository;
    }

    public virtual async Task<OperatorPresence> SetStatusAsync(
        Guid operatorUserId,
        LiveChatOperatorPresenceStatus status,
        CancellationToken cancellationToken = default)
    {
        var presence = await GetOrCreateAsync(operatorUserId, cancellationToken);
        presence.SetStatus(status, Clock.Now);
        return await _presenceRepository.UpdateAsync(presence, cancellationToken: cancellationToken);
    }

    public virtual async Task<OperatorPresence> HeartbeatAsync(Guid operatorUserId, CancellationToken cancellationToken = default)
    {
        var presence = await GetOrCreateAsync(operatorUserId, cancellationToken);
        presence.Heartbeat(Clock.Now);
        return await _presenceRepository.UpdateAsync(presence, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Operators effectively online now (stale heartbeats excluded). Optionally filtered
    /// to a candidate set (e.g. members of a team/OU resolved by the caller).
    /// </summary>
    public virtual async Task<List<Guid>> GetOnlineOperatorsAsync(
        IReadOnlyCollection<Guid>? candidateOperatorIds = null,
        CancellationToken cancellationToken = default)
    {
        var now = Clock.Now;
        List<OperatorPresence> rows;

        if (candidateOperatorIds is { Count: > 0 })
        {
            rows = await _presenceRepository.GetByOperatorsAsync(candidateOperatorIds.ToList(), CurrentTenant.Id, cancellationToken);
        }
        else
        {
            rows = await _presenceRepository.GetPotentiallyOnlineAsync(CurrentTenant.Id, cancellationToken);
        }

        return rows
            .Where(p => p.IsEffectiveOnline(now))
            .Select(p => p.OperatorUserId)
            .Distinct()
            .ToList();
    }

    public virtual async Task<Dictionary<Guid, LiveChatOperatorPresenceStatus>> GetEffectiveStatusMapAsync(
        IReadOnlyCollection<Guid> operatorUserIds,
        CancellationToken cancellationToken = default)
    {
        var now = Clock.Now;
        var rows = await _presenceRepository.GetByOperatorsAsync(operatorUserIds.ToList(), CurrentTenant.Id, cancellationToken);
        return rows.ToDictionary(p => p.OperatorUserId, p => p.EffectiveStatus(now));
    }

    protected virtual async Task<OperatorPresence> GetOrCreateAsync(Guid operatorUserId, CancellationToken cancellationToken)
    {
        return await _presenceRepository.FindByOperatorAsync(operatorUserId, CurrentTenant.Id, cancellationToken)
               ?? await _presenceRepository.InsertAsync(
                   new OperatorPresence(GuidGenerator.Create(), operatorUserId, CurrentTenant.Id),
                   autoSave: true,
                   cancellationToken: cancellationToken);
    }
}
