using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Jobs;
using SufiChain.SufiPlatform.SufiForms.Records;
using Volo.Abp.Modularity;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiForms.MongoDB;

[DependsOn(
    typeof(SufiFormsDomainModule),
    typeof(AbpMongoDbModule))]
public class SufiFormsMongoDbModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddMongoDbContext<FormsMongoDbContext>(options =>
        {
            options.AddDefaultRepositories(includeAllEntities: true);
            options.AddRepository<FormDefinition, MongoFormDefinitionRepository>();
            options.AddRepository<FormRecord, MongoFormRecordRepository>();
            options.AddRepository<FormRecordIndex, MongoFormRecordIndexRepository>();
            options.AddRepository<FormDataJob, MongoFormDataJobRepository>();
        });
    }
}
