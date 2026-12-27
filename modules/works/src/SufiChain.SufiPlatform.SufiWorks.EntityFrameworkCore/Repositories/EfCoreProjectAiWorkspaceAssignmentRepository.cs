using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiWorks.Repositories;

public class EfCoreProjectAiWorkspaceAssignmentRepository :
    EfCoreRepository<IHelpDeskDbContext, ProjectAiWorkspaceAssignment, Guid>,
    IProjectAiWorkspaceAssignmentRepository
{
    public EfCoreProjectAiWorkspaceAssignmentRepository(IDbContextProvider<IHelpDeskDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<ProjectAiWorkspaceAssignment?> FindAsync(
        Guid projectId,
        HelpDeskAiWorkspacePurpose purpose,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .FirstOrDefaultAsync(
                x => x.ProjectId == projectId && x.Purpose == purpose,
                GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<ProjectAiWorkspaceAssignment>> GetListByProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Where(x => x.ProjectId == projectId)
            .OrderBy(x => x.Purpose)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
