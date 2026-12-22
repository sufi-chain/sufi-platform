using MongoDB.Bson;
using MongoDB.Driver;
using SufiChain.SufiPlatform.Localization.Entities;
using Volo.Abp;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.Localization.MongoDB;

public static class LocalizationMongoDbContextExtensions
{
    public static void ConfigureSufiLocalization(
        this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<LocalizationText>(b =>
        {
            b.CollectionName = SufiLocalizationDbProperties.DbTablePrefix + "LocalizationTexts";
            ConfigureTextIndexes(b);
        });

        builder.Entity<LocalizationResource>(b =>
        {
            b.CollectionName = SufiLocalizationDbProperties.DbTablePrefix + "LocalizationResources";
            ConfigureResourceIndexes(b);
        });
    }

    internal static void ConfigureTextIndexes(IMongoEntityModelBuilder<LocalizationText> b)
    {
        b.ConfigureIndexes(indexes =>
        {
            indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                Builders<BsonDocument>.IndexKeys
                    .Ascending("TenantId")
                    .Ascending("ResourceName")
                    .Ascending("CultureName")
                    .Ascending("Key"),
                new CreateIndexOptions { Name = "IX_LocalizationText_TenantId_Resource_Culture_Key", Unique = true, Background = true }));
        });
    }

    internal static void ConfigureResourceIndexes(IMongoEntityModelBuilder<LocalizationResource> b)
    {
        b.ConfigureIndexes(indexes =>
        {
            indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("ResourceName"),
                new CreateIndexOptions { Name = "IX_LocalizationResource_TenantId_ResourceName", Unique = true, Background = true }));
            indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                Builders<BsonDocument>.IndexKeys.Ascending("IsEnabled"),
                new CreateIndexOptions { Name = "IX_LocalizationResource_IsEnabled", Background = true }));
        });
    }
}
