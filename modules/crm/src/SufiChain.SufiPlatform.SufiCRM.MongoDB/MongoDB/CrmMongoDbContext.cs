using MongoDB.Bson;
using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiCRM.Activities;
using SufiChain.SufiPlatform.SufiCRM.Companies;
using SufiChain.SufiPlatform.SufiCRM.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Contacts.MongoDB;
using SufiChain.SufiPlatform.SufiCRM.Deals;
using SufiChain.SufiPlatform.SufiCRM.Pipelines;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCRM.MongoDB;

[ReplaceDbContext(typeof(IContactsMongoDbContext))]
[ConnectionStringName(SufiCRMDbProperties.ConnectionStringName)]
public class CrmMongoDbContext : AbpMongoDbContext, ICrmMongoDbContext, IContactsMongoDbContext
{
    public IMongoCollection<Contact> Contacts => Collection<Contact>();
    public IMongoCollection<Company> Companies => Collection<Company>();
    public IMongoCollection<ContactCompanyLink> ContactCompanyLinks => Collection<ContactCompanyLink>();
    public IMongoCollection<Pipeline> Pipelines => Collection<Pipeline>();
    public IMongoCollection<Stage> Stages => Collection<Stage>();
    public IMongoCollection<Deal> Deals => Collection<Deal>();
    public IMongoCollection<Activity> Activities => Collection<Activity>();

    protected override void CreateModel(IMongoModelBuilder modelBuilder)
    {
        base.CreateModel(modelBuilder);
        modelBuilder.Entity<Contact>(b =>
        {
            b.CollectionName = SufiCRMContactsDbProperties.DbTablePrefix + "Contacts";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("UserIdentityId"),
                    new CreateIndexOptions { Name = "IX_Contact_UserId", Background = true }));

                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("InvitationToken"),
                    new CreateIndexOptions { Name = "IX_Contact_InvitationToken", Background = true }));

                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("Email"),
                    new CreateIndexOptions { Name = "IX_Contact_TenantId_Email", Background = true }));

                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("TelegramUserId"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_Contact_TenantId_TelegramUserId",
                        Unique = true,
                        Background = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Type("TelegramUserId", BsonType.String)
                    }));
            });
        });
        modelBuilder.Entity<Company>(b => b.CollectionName = SufiCRMDbProperties.DbTablePrefix + "Companies");
        modelBuilder.Entity<ContactCompanyLink>(b => b.CollectionName = SufiCRMDbProperties.DbTablePrefix + "ContactCompanyLinks");
        modelBuilder.Entity<Pipeline>(b => b.CollectionName = SufiCRMDbProperties.DbTablePrefix + "Pipelines");
        modelBuilder.Entity<Stage>(b => b.CollectionName = SufiCRMDbProperties.DbTablePrefix + "Stages");
        modelBuilder.Entity<Deal>(b => b.CollectionName = SufiCRMDbProperties.DbTablePrefix + "Deals");
        modelBuilder.Entity<Activity>(b => b.CollectionName = SufiCRMDbProperties.DbTablePrefix + "Activities");
    }
}
