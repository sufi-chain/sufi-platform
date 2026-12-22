using MongoDB.Bson;
using MongoDB.Driver;
using SufiChain.SufiPlatform.BlobDatabase;
using Volo.Abp;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.BlobDatabase.MongoDB;

public static class SufiBlobDatabaseMongoDbContextExtensions
{
    public static void ConfigureSufiBlobDatabase(this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<DatabaseBlobContainer>(b =>
        {
            b.CollectionName = SufiBlobDatabaseDbProperties.DbTablePrefix + "BlobContainers";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("Name"),
                    new CreateIndexOptions { Name = "IX_DatabaseBlobContainer_TenantId_Name", Unique = true, Background = true }));
            });
        });

        builder.Entity<DatabaseBlob>(b =>
        {
            b.CollectionName = SufiBlobDatabaseDbProperties.DbTablePrefix + "Blobs";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("ContainerId").Ascending("Name"),
                    new CreateIndexOptions { Name = "IX_DatabaseBlob_TenantId_ContainerId_Name", Unique = true, Background = true }));
            });
        });
    }
}
