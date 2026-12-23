using MongoDB.Bson;
using MongoDB.Driver;
using Volo.Abp;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.MongoDB;

public static class SufiFinancePaymentsMongoDbContextExtensions
{
    public static void ConfigureSufiFinancePayments(this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<PaymentRequest>(entity =>
        {
            entity.CollectionName = SufiFinancePaymentsDbProperties.DbTablePrefix + "PaymentRequests";
            entity.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(CreateUniqueSoftDeleteIndex(
                    "IX_PaymentRequest_TenantId_TrackingNumber",
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("TrackingNumber")));
                indexes.CreateOne(CreateUniqueSoftDeleteIndex(
                    "IX_PaymentRequest_TenantId_CallbackToken",
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("CallbackToken")));
                indexes.CreateOne(CreateUniqueSoftDeleteIndex(
                    "IX_PaymentRequest_CallbackToken",
                    Builders<BsonDocument>.IndexKeys.Ascending("CallbackToken")));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("IdempotencyKey"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_PaymentRequest_TenantId_IdempotencyKey",
                        Background = true,
                        Unique = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.And(
                            Builders<BsonDocument>.Filter.Eq("IsDeleted", false),
                            new BsonDocument("IdempotencyKey", new BsonDocument("$type", "string")))
                    }));
                indexes.CreateOne(CreateIndex(
                    "IX_PaymentRequest_TenantId_GatewayConfigId",
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("GatewayConfigId")));
                indexes.CreateOne(CreateIndex(
                    "IX_PaymentRequest_TenantId_ProviderKey",
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("ProviderKey")));
                indexes.CreateOne(CreateIndex(
                    "IX_PaymentRequest_TenantId_ProviderKey_GatewayReference",
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantId")
                        .Ascending("ProviderKey")
                        .Ascending("GatewayReference")));
                indexes.CreateOne(CreateUniquePartialSoftDeleteIndex(
                    "IX_PaymentRequest_ProviderKey_GatewayReference",
                    Builders<BsonDocument>.IndexKeys.Ascending("ProviderKey").Ascending("GatewayReference"),
                    "GatewayReference"));
                indexes.CreateOne(CreateUniquePartialSoftDeleteIndex(
                    "IX_PaymentRequest_ProviderKey_ProviderReference",
                    Builders<BsonDocument>.IndexKeys.Ascending("ProviderKey").Ascending("ProviderReference"),
                    "ProviderReference"));
                indexes.CreateOne(CreateIndex(
                    "IX_PaymentRequest_TenantId_Status_ExpiresAt",
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("Status").Ascending("ExpiresAt")));
                indexes.CreateOne(CreateIndex(
                    "IX_PaymentRequest_TenantId_LinkedEntity",
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantId")
                        .Ascending("LinkedEntityType")
                        .Ascending("LinkedEntityId")));
            });
        });

        builder.Entity<GatewayConfig>(entity =>
        {
            entity.CollectionName = SufiFinancePaymentsDbProperties.DbTablePrefix + "GatewayConfigs";
            entity.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(CreateIndex(
                    "IX_GatewayConfig_TenantId_ProviderKey",
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("ProviderKey")));
                indexes.CreateOne(CreateIndex(
                    "IX_GatewayConfig_TenantId_IsActive_SortOrder",
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantId")
                        .Ascending("IsActive")
                        .Ascending("SortOrder")));
                indexes.CreateOne(CreateIndex(
                    "IX_GatewayConfig_TenantId_Environment_IsActive",
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantId")
                        .Ascending("Environment")
                        .Ascending("IsActive")));
                indexes.CreateOne(CreateIndex(
                    "IX_GatewayConfig_TenantId_SupportedCurrencyCodes",
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantId")
                        .Ascending("_supportedCurrencyCodes")));
            });
        });

        builder.Entity<MongoPaymentTrackingNumberSequence>(entity =>
        {
            entity.CollectionName = SufiFinancePaymentsDbProperties.DbTablePrefix + "TrackingNumberSequences";
            entity.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(CreateUniqueIndex(
                    "IX_PaymentTrackingNumberSequence_TenantId",
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId")));
            });
        });

        builder.Entity<PaymentReconciliationRun>(entity =>
        {
            entity.CollectionName = SufiFinancePaymentsDbProperties.DbTablePrefix + "ReconciliationRuns";
            entity.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(CreateUniqueSoftDeleteIndex(
                    "IX_PaymentReconciliationRun_TenantId_GatewayConfigId_ReportDay",
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("GatewayConfigId").Ascending("ReportDay")));
            });
        });
    }

    private static CreateIndexModel<BsonDocument> CreateIndex(string name, IndexKeysDefinition<BsonDocument> keys)
    {
        return new CreateIndexModel<BsonDocument>(
            keys,
            new CreateIndexOptions { Name = name, Background = true });
    }

    private static CreateIndexModel<BsonDocument> CreateUniqueIndex(
        string name,
        IndexKeysDefinition<BsonDocument> keys)
    {
        return new CreateIndexModel<BsonDocument>(
            keys,
            new CreateIndexOptions { Name = name, Background = true, Unique = true });
    }

    private static CreateIndexModel<BsonDocument> CreateUniqueSoftDeleteIndex(
        string name,
        IndexKeysDefinition<BsonDocument> keys)
    {
        return new CreateIndexModel<BsonDocument>(
            keys,
            new CreateIndexOptions<BsonDocument>
            {
                Name = name,
                Background = true,
                Unique = true,
                PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
            });
    }

    private static CreateIndexModel<BsonDocument> CreateUniquePartialSoftDeleteIndex(
        string name,
        IndexKeysDefinition<BsonDocument> keys,
        string requiredField)
    {
        return new CreateIndexModel<BsonDocument>(
            keys,
            new CreateIndexOptions<BsonDocument>
            {
                Name = name,
                Background = true,
                Unique = true,
                PartialFilterExpression = Builders<BsonDocument>.Filter.And(
                    Builders<BsonDocument>.Filter.Eq("IsDeleted", false),
                    new BsonDocument(requiredField, new BsonDocument("$type", "string")))
            });
    }
}
