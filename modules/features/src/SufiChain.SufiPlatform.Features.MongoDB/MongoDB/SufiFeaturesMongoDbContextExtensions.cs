using MongoDB.Bson;
using MongoDB.Driver;
using Volo.Abp;
using SufiChain.SufiPlatform.Features;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.Features.MongoDB;

public static class SufiFeaturesMongoDbContextExtensions
{
    public static void ConfigureSufiFeatures(this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<FeatureGroupDefinitionRecord>(b =>
        {
            b.CollectionName = SufiFeaturesDbProperties.DbTablePrefix + "FeatureGroups";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("Name"),
                    new CreateIndexOptions { Name = "IX_FeatureGroup_Name", Unique = true, Background = true }));
            });
        });

        builder.Entity<FeatureDefinitionRecord>(b =>
        {
            b.CollectionName = SufiFeaturesDbProperties.DbTablePrefix + "Features";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("Name"),
                    new CreateIndexOptions { Name = "IX_Feature_Name", Unique = true, Background = true }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("GroupName"),
                    new CreateIndexOptions { Name = "IX_Feature_GroupName", Background = true }));
            });
        });

        builder.Entity<FeatureValue>(b =>
        {
            b.CollectionName = SufiFeaturesDbProperties.DbTablePrefix + "FeatureValues";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("Name").Ascending("ProviderName").Ascending("ProviderKey"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_FeatureValue_Name_Provider",
                        Unique = true,
                        Background = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.And(
                            Builders<BsonDocument>.Filter.Type("ProviderName", BsonType.String),
                            Builders<BsonDocument>.Filter.Type("ProviderKey", BsonType.String))
                    }));
            });
        });
    }
}
