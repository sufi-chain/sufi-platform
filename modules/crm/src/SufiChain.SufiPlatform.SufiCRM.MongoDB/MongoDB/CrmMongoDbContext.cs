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
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("UserIdentityId"),
                    new CreateIndexOptions { Name = "IX_Contact_TenantId_UserId", Background = true }));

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
                        PartialFilterExpression = Builders<BsonDocument>.Filter.And(
                            Builders<BsonDocument>.Filter.Type("TelegramUserId", BsonType.String),
                            Builders<BsonDocument>.Filter.Eq("IsDeleted", false))
                    }));
            });
        });
        modelBuilder.Entity<Company>(b =>
        {
            b.CollectionName = SufiCRMDbProperties.DbTablePrefix + "Companies";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("Name"),
                    new CreateIndexOptions { Name = "IX_Company_TenantId_Name", Background = true }));
            });
        });
        modelBuilder.Entity<ContactCompanyLink>(b =>
        {
            b.CollectionName = SufiCRMDbProperties.DbTablePrefix + "ContactCompanyLinks";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("ContactId").Ascending("CompanyId"),
                    new CreateIndexOptions { Name = "IX_ContactCompanyLink_TenantId_ContactId_CompanyId", Unique = true, Background = true }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("CompanyId"),
                    new CreateIndexOptions { Name = "IX_ContactCompanyLink_TenantId_CompanyId", Background = true }));
            });
        });
        modelBuilder.Entity<Pipeline>(b =>
        {
            b.CollectionName = SufiCRMDbProperties.DbTablePrefix + "Pipelines";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("IsDefault"),
                    new CreateIndexOptions { Name = "IX_Pipeline_TenantId_IsDefault", Background = true }));
            });
        });
        modelBuilder.Entity<Stage>(b =>
        {
            b.CollectionName = SufiCRMDbProperties.DbTablePrefix + "Stages";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("PipelineId").Ascending("SortOrder"),
                    new CreateIndexOptions { Name = "IX_Stage_TenantId_PipelineId_SortOrder", Background = true }));
            });
        });
        modelBuilder.Entity<Deal>(b =>
        {
            b.CollectionName = SufiCRMDbProperties.DbTablePrefix + "Deals";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("PipelineId").Ascending("StageId"),
                    new CreateIndexOptions { Name = "IX_Deal_TenantId_PipelineId_StageId", Background = true }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("CompanyId"),
                    new CreateIndexOptions { Name = "IX_Deal_TenantId_CompanyId", Background = true }));
            });
        });
        modelBuilder.Entity<Activity>(b =>
        {
            b.CollectionName = SufiCRMDbProperties.DbTablePrefix + "Activities";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("DealId").Ascending("OccurredAt"),
                    new CreateIndexOptions { Name = "IX_Activity_TenantId_DealId_OccurredAt", Background = true }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("CompanyId").Ascending("OccurredAt"),
                    new CreateIndexOptions { Name = "IX_Activity_TenantId_CompanyId_OccurredAt", Background = true }));
            });
        });
    }
}
