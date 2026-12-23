using MongoDB.Bson;
using MongoDB.Driver;
using Volo.Abp;
using Volo.Abp.MongoDB;
using SufiChain.SufiPlatform.Tenants;

namespace SufiChain.SufiPlatform.Tenants.MongoDB;

public static class SufiTenantsMongoDbContextExtensions
{
    public static void ConfigureSufiTenants(
        this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<Tenant>(b =>
        {
            b.CollectionName = SufiTenantsDbProperties.DbTablePrefix + "Tenants";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("Name"),
                    new CreateIndexOptions { Name = "IX_Tenant_Name", Background = true }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("NormalizedName"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_Tenant_NormalizedName",
                        Unique = true,
                        Background = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("EditionId"),
                    new CreateIndexOptions { Name = "IX_Tenant_EditionId", Background = true }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("DatabaseName"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_Tenant_DatabaseName",
                        Unique = true,
                        Background = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.And(
                            Builders<BsonDocument>.Filter.Type("DatabaseName", BsonType.String),
                            Builders<BsonDocument>.Filter.Eq("IsDeleted", false))
                    }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("PrimarySubdomain"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_Tenant_PrimarySubdomain",
                        Unique = true,
                        Background = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.And(
                            Builders<BsonDocument>.Filter.Type("PrimarySubdomain", BsonType.String),
                            Builders<BsonDocument>.Filter.Eq("IsDeleted", false))
                    }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("Domains.Host"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_Tenant_Domains_Host",
                        Unique = true,
                        Background = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
            });
        });
    }
}
