using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiWorks.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Repositories;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiWorks;

[DependsOn(
    typeof(HelpDeskDomainModule),
    typeof(AbpEntityFrameworkCoreModule)
)]
public class HelpDeskEntityFrameworkCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<HelpDeskDbContext>(options =>
        {
            options.AddDefaultRepositories<IHelpDeskDbContext>();
            options.AddRepository<HelpDeskProject, EfCoreHelpDeskProjectRepository>();
            options.AddRepository<ProjectAiWorkspaceAssignment, EfCoreProjectAiWorkspaceAssignmentRepository>();
            options.AddRepository<HelpDeskProjectAccessGrant, EfCoreHelpDeskProjectAccessGrantRepository>();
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
