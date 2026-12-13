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
        });
        builder.Entity<ChartOfAccounts>(entity =>
        {
            entity.CollectionName = SufiFinanceDbProperties.DbTablePrefix + "ChartsOfAccounts";
        });
        builder.Entity<Dimension>(entity =>
        {
            entity.CollectionName = SufiFinanceDbProperties.DbTablePrefix + "Dimensions";
        });
        builder.Entity<FiscalYear>(entity =>
        {
            entity.CollectionName = SufiFinanceDbProperties.DbTablePrefix + "FiscalYears";
        });
        builder.Entity<Journal>(entity =>
        {
            entity.CollectionName = SufiFinanceDbProperties.DbTablePrefix + "Journals";
        });
        builder.Entity<JournalEntry>(entity =>
        {
            entity.CollectionName = SufiFinanceDbProperties.DbTablePrefix + "JournalEntries";
        });
        builder.Entity<PostingRule>(entity =>
        {
            entity.CollectionName = SufiFinanceDbProperties.DbTablePrefix + "PostingRules";
        });
    }
}
