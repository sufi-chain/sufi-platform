using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Contacts.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Repositories;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts;

[DependsOn(
    typeof(SufiCRMContactsDomainModule),
    typeof(AbpEntityFrameworkCoreModule)
)]
public class SufiCRMContactsEntityFrameworkCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<ContactsDbContext>(options =>
        {
            options.AddDefaultRepositories<IContactsDbContext>(includeAllEntities: false);
            options.AddRepository<Contact, EfCoreContactRepository>();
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
