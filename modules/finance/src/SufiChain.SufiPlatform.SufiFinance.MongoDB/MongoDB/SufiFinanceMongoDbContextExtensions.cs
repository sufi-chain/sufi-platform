using MongoDB.Bson;
using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiFinance.Accounting;
using SufiChain.SufiPlatform.SufiFinance.Currencies;
using Volo.Abp;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiFinance.MongoDB;

public static class SufiFinanceMongoDbContextExtensions
{
    public static void ConfigureSufiFinance(this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<Currency>(entity =>
        {
            entity.CollectionName = SufiFinanceDbProperties.DbTablePrefix + "Currencies";
            entity.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(CreateUniqueSoftDeleteIndex(
                    "IX_Currency_TenantId_Code",
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("Code")));
            });
        });
        builder.Entity<ChartOfAccounts>(entity =>
        {
            entity.CollectionName = SufiFinanceDbProperties.DbTablePrefix + "ChartsOfAccounts";
        });
        builder.Entity<Dimension>(entity =>
        {
            entity.CollectionName = SufiFinanceDbProperties.DbTablePrefix + "Dimensions";
            entity.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(CreateUniqueSoftDeleteIndex(
                    "IX_Dimension_TenantId_Code",
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("Code")));
            });
        });
        builder.Entity<FiscalYear>(entity =>
        {
            entity.CollectionName = SufiFinanceDbProperties.DbTablePrefix + "FiscalYears";
        });
        builder.Entity<Journal>(entity =>
        {
            entity.CollectionName = SufiFinanceDbProperties.DbTablePrefix + "Journals";
            entity.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(CreateUniqueSoftDeleteIndex(
                    "IX_Journal_TenantId_Code",
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("Code")));
            });
        });
        builder.Entity<JournalEntry>(entity =>
        {
            entity.CollectionName = SufiFinanceDbProperties.DbTablePrefix + "JournalEntries";
            entity.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(CreateUniqueSoftDeleteIndex(
                    "IX_JournalEntry_TenantId_EntryNumber",
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("EntryNumber")));
            });
        });
        builder.Entity<PostingRule>(entity =>
        {
            entity.CollectionName = SufiFinanceDbProperties.DbTablePrefix + "PostingRules";
            entity.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(CreateUniqueSoftDeleteIndex(
                    "IX_PostingRule_TenantId_RuleKey",
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("RuleKey")));
            });
        });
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
