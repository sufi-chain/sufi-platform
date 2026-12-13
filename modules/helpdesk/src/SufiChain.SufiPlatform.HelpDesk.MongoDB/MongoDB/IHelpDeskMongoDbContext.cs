using MongoDB.Driver;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using Volo.Abp.Data;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.HelpDesk.MongoDB;

[ConnectionStringName(SufiHelpDeskDbProperties.ConnectionStringName)]
public interface IHelpDeskMongoDbContext : IAbpMongoDbContext
{
    IMongoCollection<HelpDeskProject> HelpDeskProjects { get; }
    IMongoCollection<ProjectAiWorkspaceAssignment> ProjectAiWorkspaceAssignments { get; }
    IMongoCollection<HelpDeskProjectAccessGrant> ProjectAccessGrants { get; }
}
