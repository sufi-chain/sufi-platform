using MongoDB.Bson;
using MongoDB.Driver;
using Volo.Abp;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.ShortLinks.MongoDB.MongoDB;

public static class SufiShortLinksMongoDbContextExtensions
{
    public static void ConfigureSufiShortLinks(this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<ShortUrl>(b =>
        {
            b.CollectionName = SufiShortLinksDbProperties.DbTablePrefix + "ShortUrls";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("ShortCode"),
                    new CreateIndexOptions { Name = "IX_ShortUrl_TenantId_ShortCode", Unique = true, Background = true }));

                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Descending("CreationTime"),
                    new CreateIndexOptions { Name = "IX_ShortUrl_TenantId_CreationTime", Background = true }));
            });
        });

        builder.Entity<ShortUrlClick>(b =>
        {
            b.CollectionName = SufiShortLinksDbProperties.DbTablePrefix + "ShortUrlClicks";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("ShortUrlId"),
                    new CreateIndexOptions { Name = "IX_ShortUrlClick_ShortUrlId", Background = true }));

                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("ClickedAt"),
                    new CreateIndexOptions { Name = "IX_ShortUrlClick_ClickedAt", Background = true }));

                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("ShortUrlId").Ascending("DedupKey"),
                    new CreateIndexOptions { Name = "IX_ShortUrlClick_ShortUrlId_DedupKey", Background = true }));
            });
        });
    }
}
