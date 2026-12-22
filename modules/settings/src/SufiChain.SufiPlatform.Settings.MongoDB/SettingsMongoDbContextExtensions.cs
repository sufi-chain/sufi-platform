using MongoDB.Bson;
using MongoDB.Driver;
using Volo.Abp;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.Settings.MongoDB;

public static class SettingsMongoDbContextExtensions
{
    public static void ConfigureSettings(
        this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<Setting>(b =>
        {
            b.CollectionName = SufiSettingsDbProperties.DbTablePrefix + "Settings";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("Name").Ascending("ProviderName").Ascending("ProviderKey"),
                    new CreateIndexOptions { Name = "IX_Setting_Name_Provider", Unique = true, Background = true }));
            });
        });

        builder.Entity<SettingDefinitionRecord>(b =>
        {
            b.CollectionName = SufiSettingsDbProperties.DbTablePrefix + "SettingDefinitions";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("Name"),
                    new CreateIndexOptions { Name = "IX_SettingDefinition_Name", Unique = true, Background = true }));
            });
        });
    }
}
