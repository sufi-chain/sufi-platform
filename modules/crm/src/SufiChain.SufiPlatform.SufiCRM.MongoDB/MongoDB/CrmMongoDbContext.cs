using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiCRM.Activities;
using SufiChain.SufiPlatform.SufiCRM.Companies;
using SufiChain.SufiPlatform.SufiCRM.Deals;
using SufiChain.SufiPlatform.SufiCRM.Pipelines;
using Volo.Abp.Data;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCRM.MongoDB;

[ConnectionStringName(SufiCRMDbProperties.ConnectionStringName)]
public class CrmMongoDbContext : AbpMongoDbContext, ICrmMongoDbContext
{
    public IMongoCollection<Company> Companies => Collection<Company>();
    public IMongoCollection<ContactCompanyLink> ContactCompanyLinks => Collection<ContactCompanyLink>();
    public IMongoCollection<Pipeline> Pipelines => Collection<Pipeline>();
    public IMongoCollection<Stage> Stages => Collection<Stage>();
    public IMongoCollection<Deal> Deals => Collection<Deal>();
    public IMongoCollection<Activity> Activities => Collection<Activity>();

    protected override void CreateModel(IMongoModelBuilder modelBuilder)
    {
        base.CreateModel(modelBuilder);
        modelBuilder.Entity<Company>(b => b.CollectionName = SufiCRMDbProperties.DbTablePrefix + "Companies");
        modelBuilder.Entity<ContactCompanyLink>(b => b.CollectionName = SufiCRMDbProperties.DbTablePrefix + "ContactCompanyLinks");
        modelBuilder.Entity<Pipeline>(b => b.CollectionName = SufiCRMDbProperties.DbTablePrefix + "Pipelines");
        modelBuilder.Entity<Stage>(b => b.CollectionName = SufiCRMDbProperties.DbTablePrefix + "Stages");
        modelBuilder.Entity<Deal>(b => b.CollectionName = SufiCRMDbProperties.DbTablePrefix + "Deals");
        modelBuilder.Entity<Activity>(b => b.CollectionName = SufiCRMDbProperties.DbTablePrefix + "Activities");
    }
}
