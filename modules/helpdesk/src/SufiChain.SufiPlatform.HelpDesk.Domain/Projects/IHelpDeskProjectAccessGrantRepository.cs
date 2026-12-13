using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.HelpDesk.Projects;

public interface IHelpDeskProjectAccessGrantRepository : IRepository<HelpDeskProjectAccessGrant, Guid>
{
    Task<HelpDeskProjectAccessGrant?> FindAsync(
        Guid projectId,
        HelpDeskProjectAccessPrincipalKind principalKind,
        Guid principalId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Finds the grant even when it was revoked. The unique key still belongs to that row.
    /// </summary>
    Task<HelpDeskProjectAccessGrant?> FindIncludingDeletedAsync(
        Guid projectId,
        HelpDeskProjectAccessPrincipalKind principalKind,
        Guid principalId,
        CancellationToken cancellationToken = default);

    Task<List<HelpDeskProjectAccessGrant>> GetListByProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<List<HelpDeskProjectAccessGrant>> GetListForActorAsync(
        Guid? userId,
        IReadOnlyCollection<Guid> roleIds,
        IReadOnlyCollection<Guid> organizationUnitIds,
        CancellationToken cancellationToken = default);
}
