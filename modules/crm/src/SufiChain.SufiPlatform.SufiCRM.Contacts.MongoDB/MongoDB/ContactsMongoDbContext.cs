using MongoDB.Bson;
using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using Volo.Abp.Data;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.MongoDB;

[ConnectionStringName(SufiCRMContactsDbProperties.ConnectionStringName)]
public class ContactsMongoDbContext : AbpMongoDbContext, IContactsMongoDbContext
{
    public IMongoCollection<Contact> Contacts => Collection<Contact>();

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
    }
}
