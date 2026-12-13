using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.HelpDesk.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Repositories;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.HelpDesk;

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
            options.Databases.Configure(SufiHelpDeskDbProperties.ConnectionStringName, db =>
            {
                db.IsUsedByTenants = true;
            });
        });
    }
}
