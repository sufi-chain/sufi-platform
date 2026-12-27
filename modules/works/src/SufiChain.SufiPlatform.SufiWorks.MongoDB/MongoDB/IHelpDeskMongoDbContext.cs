using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using Volo.Abp.Data;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiWorks.MongoDB;

[ConnectionStringName(SufiWorksDbProperties.ConnectionStringName)]
public interface IHelpDeskMongoDbContext : IAbpMongoDbContext
{
    IMongoCollection<HelpDeskProject> HelpDeskProjects { get; }
    IMongoCollection<ProjectAiWorkspaceAssignment> ProjectAiWorkspaceAssignments { get; }
    IMongoCollection<HelpDeskProjectAccessGrant> ProjectAccessGrants { get; }
}
