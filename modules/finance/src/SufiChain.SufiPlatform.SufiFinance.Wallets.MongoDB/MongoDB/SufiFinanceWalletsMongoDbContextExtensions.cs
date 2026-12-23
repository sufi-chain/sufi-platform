using MongoDB.Bson;
using MongoDB.Driver;
using Volo.Abp;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets.MongoDB;

public static class SufiFinanceWalletsMongoDbContextExtensions
{
    public static void ConfigureSufiFinanceWallets(this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<Wallet>(entity =>
        {
            entity.CollectionName = SufiFinanceWalletsDbProperties.DbTablePrefix + "Wallets";
            entity.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(CreateUniqueSoftDeleteIndex(
                    "IX_Wallet_TenantId_Owner_Currency",
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantId")
                        .Ascending("OwnerType")
                        .Ascending("OwnerId")
                        .Ascending("CurrencyCode")));
                indexes.CreateOne(CreateIndex(
                    "IX_Wallet_TenantId_Status",
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("Status")));
                indexes.CreateOne(CreateUniqueIndex(
                    "IX_Wallet_Entries_IdempotencyKey",
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantId")
                        .Ascending("_entries.IdempotencyKey")));
                indexes.CreateOne(CreateUniqueIndex(
                    "IX_Wallet_Reservations_IdempotencyKey",
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantId")
                        .Ascending("_reservations.IdempotencyKey")));
                indexes.CreateOne(CreateIndex(
                    "IX_Wallet_Entries_OccurredAt",
                    Builders<BsonDocument>.IndexKeys.Ascending("_entries.OccurredAt")));
                indexes.CreateOne(CreateIndex(
                    "IX_Wallet_Entries_Source",
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("_entries.SourceType")
                        .Ascending("_entries.SourceId")));
                indexes.CreateOne(CreateIndex(
                    "IX_Wallet_Reservations_Status_ExpiresAt",
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("_reservations.Status")
                        .Ascending("_reservations.ExpiresAt")));
                indexes.CreateOne(CreateIndex(
                    "IX_Wallet_Reservations_Source",
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("_reservations.SourceType")
                        .Ascending("_reservations.SourceId")));
            });
        });

        builder.Entity<AiCreditLedger>(entity =>
        {
            entity.CollectionName = SufiFinanceWalletsDbProperties.DbTablePrefix + "AiCreditLedgers";
            entity.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(CreateUniqueSoftDeleteIndex(
                    "IX_AiCreditLedger_SubjectTenantId",
                    Builders<BsonDocument>.IndexKeys.Ascending("SubjectTenantId")));
                indexes.CreateOne(CreateIndex(
                    "IX_AiCreditLedger_PlanId",
                    Builders<BsonDocument>.IndexKeys.Ascending("PlanId")));
            });
        });

        builder.Entity<AiCreditLedgerEntry>(entity =>
        {
            entity.CollectionName = SufiFinanceWalletsDbProperties.DbTablePrefix + "AiCreditLedgerEntries";
            entity.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(CreateUniqueIndex(
                    "IX_AiCreditLedgerEntry_LedgerId_SourceKey",
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("LedgerId")
                        .Ascending("SourceKey")));
                indexes.CreateOne(CreateIndex(
                    "IX_AiCreditLedgerEntry_LedgerId_OccurredAt",
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("LedgerId")
                        .Ascending("OccurredAt")));
            });
        });
    }

    private static CreateIndexModel<BsonDocument> CreateIndex(
        string name,
        IndexKeysDefinition<BsonDocument> keys)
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
}
