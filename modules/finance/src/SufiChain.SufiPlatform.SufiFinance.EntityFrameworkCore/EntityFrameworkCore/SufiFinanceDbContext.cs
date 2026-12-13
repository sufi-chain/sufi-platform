using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiFinance.Accounting;
using SufiChain.SufiPlatform.SufiFinance.Currencies;
using SufiChain.SufiPlatform.SufiFinance.EntityFrameworkCore.Eventing;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiFinance.EntityFrameworkCore;

[ConnectionStringName(SufiFinanceDbProperties.ConnectionStringName)]
public class SufiFinanceDbContext : AbpDbContext<SufiFinanceDbContext>, ISufiFinanceDbContext
{
    public DbSet<Currency> Currencies { get; set; } = null!;
    public DbSet<ChartOfAccounts> ChartsOfAccounts { get; set; } = null!;
    public DbSet<Account> Accounts { get; set; } = null!;
    public DbSet<Dimension> Dimensions { get; set; } = null!;
    public DbSet<Journal> Journals { get; set; } = null!;
    public DbSet<JournalEntry> JournalEntries { get; set; } = null!;
    public DbSet<PostingRule> PostingRules { get; set; } = null!;
    public DbSet<FiscalYear> FiscalYears { get; set; } = null!;
    public DbSet<EventInboxReceiptRecord> EventInboxReceipts { get; set; } = null!;

    public SufiFinanceDbContext(DbContextOptions<SufiFinanceDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ConfigureSufiFinance();
    }
}
