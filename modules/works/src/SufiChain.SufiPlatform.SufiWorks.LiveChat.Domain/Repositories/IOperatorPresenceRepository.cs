using SufiChain.SufiPlatform.SufiWorks.LiveChat.Presence;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Repositories;

public interface IOperatorPresenceRepository : IRepository<OperatorPresence, Guid>
{
    /// <summary>One row per operator per tenant.</summary>
    Task<OperatorPresence?> FindByOperatorAsync(Guid operatorUserId, Guid? tenantId = null, CancellationToken cancellationToken = default);

    /// <summary>All presence rows for a set of operators (bulk presence lookup).</summary>
    Task<List<OperatorPresence>> GetByOperatorsAsync(List<Guid> operatorUserIds, Guid? tenantId = null, CancellationToken cancellationToken = default);

    /// <summary>Rows whose stored status is not Offline (callers apply effective-stale logic).</summary>
    Task<List<OperatorPresence>> GetPotentiallyOnlineAsync(Guid? tenantId = null, CancellationToken cancellationToken = default);
}
