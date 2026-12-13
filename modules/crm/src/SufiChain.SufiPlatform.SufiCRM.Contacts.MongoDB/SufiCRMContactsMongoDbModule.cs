using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Contacts.MongoDB;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Repositories;
using Volo.Abp.Data;
using Volo.Abp.Modularity;

using Volo.Abp.MongoDB;
namespace SufiChain.SufiPlatform.SufiCRM.Contacts;

[DependsOn(
    typeof(SufiCRMContactsDomainModule),
    typeof(AbpMongoDbModule)
)]
public class SufiCRMContactsMongoDbModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddMongoDbContext<ContactsMongoDbContext>(options =>
        {
            options.AddDefaultRepositories();
            options.AddRepository<Contact, MongoContactRepository>();
        });

        Configure<AbpDbConnectionOptions>(options =>
        {
            options.Databases.Configure(SufiCRMContactsDbProperties.ConnectionStringName, db =>
            {
                db.IsUsedByTenants = true;
            });
        });
    }
}
