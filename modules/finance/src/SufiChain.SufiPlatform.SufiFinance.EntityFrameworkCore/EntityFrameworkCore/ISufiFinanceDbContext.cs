using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiFinance.Accounting;
using SufiChain.SufiPlatform.SufiFinance.Currencies;
using SufiChain.SufiPlatform.SufiFinance.EntityFrameworkCore.Eventing;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiFinance.EntityFrameworkCore;

[ConnectionStringName(SufiFinanceDbProperties.ConnectionStringName)]
public interface ISufiFinanceDbContext : IEfCoreDbContext
{
    DbSet<Currency> Currencies { get; }
    DbSet<ChartOfAccounts> ChartsOfAccounts { get; }
    DbSet<Account> Accounts { get; }
    DbSet<Dimension> Dimensions { get; }
    DbSet<Journal> Journals { get; }
    DbSet<JournalEntry> JournalEntries { get; }
    DbSet<PostingRule> PostingRules { get; }
    DbSet<FiscalYear> FiscalYears { get; }
    DbSet<EventInboxReceiptRecord> EventInboxReceipts { get; }
}
