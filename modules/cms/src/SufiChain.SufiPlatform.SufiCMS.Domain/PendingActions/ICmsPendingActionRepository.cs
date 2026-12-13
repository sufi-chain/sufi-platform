using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiCMS.PendingActions;

public interface ICmsPendingActionRepository : IRepository<CmsPendingAction, Guid>
{
    Task<List<CmsPendingAction>> GetListByUserAsync(Guid userId, Guid? hooshvareSessionId = null, CmsPendingActionStatus? status = null, Guid? pageId = null, CancellationToken cancellationToken = default);

    Task<long> GetConfirmedCountSinceAsync(CmsPendingActionKind kind, DateTime since, CancellationToken cancellationToken = default);

    Task<List<CmsPendingAction>> GetPendingByKindAsync(CmsPendingActionKind kind, Guid? pageId, DateTime now, CancellationToken cancellationToken = default);
}
