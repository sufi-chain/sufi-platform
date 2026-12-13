using MongoDB.Driver;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using Volo.Abp.Data;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.HelpDesk.MongoDB;

[ConnectionStringName(SufiHelpDeskDbProperties.ConnectionStringName)]
public class HelpDeskMongoDbContext : AbpMongoDbContext, IHelpDeskMongoDbContext
{
    public IMongoCollection<HelpDeskProject> HelpDeskProjects => Collection<HelpDeskProject>();
    public IMongoCollection<ProjectAiWorkspaceAssignment> ProjectAiWorkspaceAssignments => Collection<ProjectAiWorkspaceAssignment>();
    public IMongoCollection<HelpDeskProjectAccessGrant> ProjectAccessGrants => Collection<HelpDeskProjectAccessGrant>();

    protected override void CreateModel(IMongoModelBuilder modelBuilder)
    {
        base.CreateModel(modelBuilder);
        modelBuilder.ConfigureHelpDesk();
    }
}
