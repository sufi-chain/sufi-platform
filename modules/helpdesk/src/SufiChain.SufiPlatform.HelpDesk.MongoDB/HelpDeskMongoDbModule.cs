using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.HelpDesk.MongoDB;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Repositories;
using Volo.Abp.Data;
using Volo.Abp.Modularity;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.HelpDesk;

[DependsOn(
    typeof(HelpDeskDomainModule),
    typeof(AbpMongoDbModule)
)]
public class HelpDeskMongoDbModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddMongoDbContext<HelpDeskMongoDbContext>(options =>
        {
            options.AddDefaultRepositories();
            options.AddRepository<HelpDeskProject, MongoHelpDeskProjectRepository>();
            options.AddRepository<ProjectAiWorkspaceAssignment, MongoProjectAiWorkspaceAssignmentRepository>();
            options.AddRepository<HelpDeskProjectAccessGrant, MongoHelpDeskProjectAccessGrantRepository>();
        });

        Configure<AbpDbConnectionOptions>(options =>
        {
            options.Databases.Configure(SufiHelpDeskDbProperties.ConnectionStringName, db =>
            {
                db.IsUsedByTenants = true;
            });
        });
    }
}
