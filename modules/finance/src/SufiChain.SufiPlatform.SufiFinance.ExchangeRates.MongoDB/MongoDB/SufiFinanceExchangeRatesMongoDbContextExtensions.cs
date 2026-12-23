using MongoDB.Bson;
using MongoDB.Driver;
using Volo.Abp;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates.MongoDB;

public static class SufiFinanceExchangeRatesMongoDbContextExtensions
{
    public static void ConfigureSufiFinanceExchangeRates(this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<ExchangeProviderConfig>(entity =>
        {
            entity.CollectionName = SufiFinanceExchangeRatesDbProperties.DbTablePrefix + "ProviderConfigs";
            entity.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("ProviderKey"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_ExchangeProvider_Tenant_Key",
                        Background = true,
                        Unique = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
                indexes.CreateOne(CreateIndex(
                    "IX_ExchangeProvider_Tenant_Active_Priority",
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantId").Ascending("IsActive").Ascending("Priority")));
            });
        });

        builder.Entity<ExchangeRate>(entity =>
        {
            entity.CollectionName = SufiFinanceExchangeRatesDbProperties.DbTablePrefix + "Rates";
            entity.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(CreateIndex(
                    "IX_ExchangeRate_Tenant_Pair_Provider",
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantId").Ascending("FromCurrency").Ascending("ToCurrency").Ascending("ProviderKey")));
                indexes.CreateOne(CreateIndex(
                    "IX_ExchangeRate_Tenant_Pair_Active_Priority",
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantId").Ascending("FromCurrency").Ascending("ToCurrency")
                        .Ascending("IsActive").Ascending("Priority")));
                indexes.CreateOne(CreateIndex(
                    "IX_ExchangeRate_Tenant_Active_ExpiresAt",
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantId").Ascending("IsActive").Ascending("ExpiresAt")));
            });
        });

        builder.Entity<ConversionQuote>(entity =>
        {
            entity.CollectionName = SufiFinanceExchangeRatesDbProperties.DbTablePrefix + "Quotes";
            entity.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(CreateIndex(
                    "IX_ConversionQuote_Tenant_ExpiresAt",
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("ExpiresAt")));
                indexes.CreateOne(CreateIndex(
                    "IX_ConversionQuote_Tenant_Pair_CreatedAt",
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantId").Ascending("FromCurrency").Ascending("ToCurrency")
                        .Descending("CreatedAt")));
            });
        });
    }

    private static CreateIndexModel<BsonDocument> CreateIndex(
        string name,
        IndexKeysDefinition<BsonDocument> keys,
        bool unique = false)
    {
        return new CreateIndexModel<BsonDocument>(
            keys,
            new CreateIndexOptions { Name = name, Background = true, Unique = unique });
    }
}
