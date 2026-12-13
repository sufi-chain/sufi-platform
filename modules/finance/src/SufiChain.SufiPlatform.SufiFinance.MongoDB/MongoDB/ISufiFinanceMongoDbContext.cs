using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiFinance.Accounting;
using SufiChain.SufiPlatform.SufiFinance.Currencies;
using Volo.Abp.Data;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiFinance.MongoDB;

[ConnectionStringName(SufiFinanceDbProperties.ConnectionStringName)]
public interface ISufiFinanceMongoDbContext : IAbpMongoDbContext
{
    IMongoCollection<Currency> Currencies { get; }
    IMongoCollection<ChartOfAccounts> ChartsOfAccounts { get; }
    IMongoCollection<Dimension> Dimensions { get; }
    IMongoCollection<FiscalYear> FiscalYears { get; }
    IMongoCollection<Journal> Journals { get; }
    IMongoCollection<JournalEntry> JournalEntries { get; }
    IMongoCollection<PostingRule> PostingRules { get; }
}
