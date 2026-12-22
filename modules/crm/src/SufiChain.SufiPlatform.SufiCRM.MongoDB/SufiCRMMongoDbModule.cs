using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiCRM.Contacts;
using SufiChain.SufiPlatform.SufiCRM.MongoDB;
using Volo.Abp.Data;
using Volo.Abp.Modularity;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCRM;

[DependsOn(
    typeof(SufiCRMDomainModule),
    typeof(AbpMongoDbModule),
    typeof(SufiCRMContactsMongoDbModule)
)]
public class SufiCRMMongoDbModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddMongoDbContext<CrmMongoDbContext>(options =>
        {
            options.AddDefaultRepositories(includeAllEntities: true);
        });

        Configure<AbpDbConnectionOptions>(options =>
        {
            options.Databases.Configure(SufiCRMDbProperties.ConnectionStringName, database =>
            {
                database.IsUsedByTenants = true;
            });

            // Composition uses SufiCRM. Current appsettings still name SufiCRMContacts,
            // so that catalog is mapped onto SufiCRM. An explicit SufiCRM value still wins.
            options.Databases.Configure(SufiCRMDbProperties.ConnectionStringName, database =>
            {
                database.MapConnection(SufiCRMContactsDbProperties.ConnectionStringName);
            });
            options.Databases.Configure(SufiCRMContactsDbProperties.ConnectionStringName, database =>
            {
                database.MapConnection(SufiCRMDbProperties.ConnectionStringName);
            });
        });
    }
}
