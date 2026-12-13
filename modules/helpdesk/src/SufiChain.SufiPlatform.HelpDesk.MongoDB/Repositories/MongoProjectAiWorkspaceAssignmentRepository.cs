using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.HelpDesk;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.MongoDB;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.HelpDesk.Repositories;

public class MongoProjectAiWorkspaceAssignmentRepository :
    MongoDbRepository<IHelpDeskMongoDbContext, ProjectAiWorkspaceAssignment, Guid>,
    IProjectAiWorkspaceAssignmentRepository
{
    public MongoProjectAiWorkspaceAssignmentRepository(IMongoDbContextProvider<IHelpDeskMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<ProjectAiWorkspaceAssignment?> FindAsync(
        Guid projectId,
        HelpDeskAiWorkspacePurpose purpose,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .FirstOrDefaultAsync(
                x => x.ProjectId == projectId && x.Purpose == purpose,
                GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<ProjectAiWorkspaceAssignment>> GetListByProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .Where(x => x.ProjectId == projectId)
            .OrderBy(x => x.Purpose)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
