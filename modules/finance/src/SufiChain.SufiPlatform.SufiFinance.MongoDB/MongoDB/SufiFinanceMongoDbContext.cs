using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiFinance.Accounting;
using SufiChain.SufiPlatform.SufiFinance.Currencies;
using Volo.Abp.Data;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiFinance.MongoDB;

[ConnectionStringName(SufiFinanceDbProperties.ConnectionStringName)]
public class SufiFinanceMongoDbContext : AbpMongoDbContext, ISufiFinanceMongoDbContext
{
    public IMongoCollection<Currency> Currencies => Collection<Currency>();
    public IMongoCollection<ChartOfAccounts> ChartsOfAccounts => Collection<ChartOfAccounts>();
    public IMongoCollection<Dimension> Dimensions => Collection<Dimension>();
    public IMongoCollection<FiscalYear> FiscalYears => Collection<FiscalYear>();
    public IMongoCollection<Journal> Journals => Collection<Journal>();
    public IMongoCollection<JournalEntry> JournalEntries => Collection<JournalEntry>();
    public IMongoCollection<PostingRule> PostingRules => Collection<PostingRule>();

    protected override void CreateModel(IMongoModelBuilder modelBuilder)
    {
        base.CreateModel(modelBuilder);

        modelBuilder.ConfigureSufiFinance();
    }
}
