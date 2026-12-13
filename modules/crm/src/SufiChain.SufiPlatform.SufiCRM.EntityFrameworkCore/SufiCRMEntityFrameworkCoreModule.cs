using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiCRM.Contacts;
using SufiChain.SufiPlatform.SufiCRM.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCRM;

[DependsOn(
    typeof(SufiCRMDomainModule),
    typeof(AbpEntityFrameworkCoreModule),
    typeof(SufiCRMContactsEntityFrameworkCoreModule)
)]
public class SufiCRMEntityFrameworkCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<CrmDbContext>(options =>
        {
            options.AddDefaultRepositories(includeAllEntities: true);
        });

        Configure<AbpDbConnectionOptions>(options =>
        {
            options.Databases.Configure(SufiCRMDbProperties.ConnectionStringName, database =>
            {
                database.IsUsedByTenants = true;
            });

            // Deals uses SufiCRM. When that name is absent, use the CRM contacts
            // catalog, then Default. An explicit SufiCRM value still wins.
            options.Databases.Configure(SufiCRMContactsDbProperties.ConnectionStringName, database =>
            {
                database.MapConnection(SufiCRMDbProperties.ConnectionStringName);
            });
        });
    }
}
