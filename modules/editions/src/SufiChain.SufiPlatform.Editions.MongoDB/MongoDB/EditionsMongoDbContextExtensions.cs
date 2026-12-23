using MongoDB.Bson;
using MongoDB.Driver;
using Volo.Abp;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.Editions.MongoDB;

public static class EditionsMongoDbContextExtensions
{
    public static void ConfigureSufiEditions(this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));
        builder.Entity<Edition>(b =>
        {
            b.CollectionName = EditionsDbProperties.DbTablePrefix + "Editions";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("Name"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_Edition_Name",
                        Unique = true,
                        Background = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("Code"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_Edition_Code",
                        Unique = true,
                        Background = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
            });
        });
    }
}
