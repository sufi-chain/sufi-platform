using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Jobs;
using SufiChain.SufiPlatform.SufiForms.Records;
using SufiChain.SufiPlatform.SufiForms;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiForms.EntityFrameworkCore;

[DependsOn(
    typeof(SufiFormsDomainModule),
    typeof(AbpEntityFrameworkCoreModule))]
public class SufiFormsEntityFrameworkCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<FormsDbContext>(options =>
        {
            options.AddDefaultRepositories(includeAllEntities: true);
            options.AddRepository<FormDefinition, EfCoreFormDefinitionRepository>();
            options.AddRepository<FormRecord, EfCoreFormRecordRepository>();
            options.AddRepository<FormRecordIndex, EfCoreFormRecordIndexRepository>();
            options.AddRepository<FormDataJob, EfCoreFormDataJobRepository>();
        });

        Configure<AbpDbConnectionOptions>(options =>
        {
            options.Databases.Configure(SufiFormsDbProperties.ConnectionStringName, database =>
            {
                database.IsUsedByTenants = true;
            });
        });
    }
}
