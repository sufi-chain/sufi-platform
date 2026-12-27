using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiWorks.MongoDB;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Repositories;
using Volo.Abp.Data;
using Volo.Abp.Modularity;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiWorks;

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
            options.Databases.Configure(SufiWorksDbProperties.ConnectionStringName, db =>
            {
                db.IsUsedByTenants = true;
            });
        });
    }
}
