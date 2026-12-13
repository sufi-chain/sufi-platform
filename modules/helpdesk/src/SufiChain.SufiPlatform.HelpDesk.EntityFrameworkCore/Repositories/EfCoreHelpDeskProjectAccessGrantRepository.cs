using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using Volo.Abp;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.HelpDesk.Repositories;

public class EfCoreHelpDeskProjectAccessGrantRepository :
    EfCoreRepository<IHelpDeskDbContext, HelpDeskProjectAccessGrant, Guid>,
    IHelpDeskProjectAccessGrantRepository
{
    public EfCoreHelpDeskProjectAccessGrantRepository(IDbContextProvider<IHelpDeskDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<HelpDeskProjectAccessGrant?> FindAsync(
        Guid projectId,
        HelpDeskProjectAccessPrincipalKind principalKind,
        Guid principalId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .FirstOrDefaultAsync(
                x => x.ProjectId == projectId && x.PrincipalKind == principalKind && x.PrincipalId == principalId,
                GetCancellationToken(cancellationToken));
    }

    public virtual async Task<HelpDeskProjectAccessGrant?> FindIncludingDeletedAsync(
        Guid projectId,
        HelpDeskProjectAccessPrincipalKind principalKind,
        Guid principalId,
        CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<ISoftDelete>())
        {
            return await (await GetDbSetAsync())
                .FirstOrDefaultAsync(
                    x => x.ProjectId == projectId && x.PrincipalKind == principalKind && x.PrincipalId == principalId,
                    GetCancellationToken(cancellationToken));
        }
    }

    public virtual async Task<List<HelpDeskProjectAccessGrant>> GetListByProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Where(x => x.ProjectId == projectId)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<HelpDeskProjectAccessGrant>> GetListForActorAsync(
        Guid? userId,
        IReadOnlyCollection<Guid> roleIds,
        IReadOnlyCollection<Guid> organizationUnitIds,
        CancellationToken cancellationToken = default)
    {
        var roles = roleIds?.ToList() ?? [];
        var units = organizationUnitIds?.ToList() ?? [];
        return await (await GetDbSetAsync())
            .Where(x =>
                (userId != null && x.PrincipalKind == HelpDeskProjectAccessPrincipalKind.User && x.PrincipalId == userId)
                || (x.PrincipalKind == HelpDeskProjectAccessPrincipalKind.Role && roles.Contains(x.PrincipalId))
                || (x.PrincipalKind == HelpDeskProjectAccessPrincipalKind.OrganizationUnit && units.Contains(x.PrincipalId)))
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
