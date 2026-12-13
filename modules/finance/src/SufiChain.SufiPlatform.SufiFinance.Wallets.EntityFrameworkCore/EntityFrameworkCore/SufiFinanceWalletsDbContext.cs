using Microsoft.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets.EntityFrameworkCore;

[ConnectionStringName(SufiFinanceWalletsDbProperties.ConnectionStringName)]
public class SufiFinanceWalletsDbContext
    : AbpDbContext<SufiFinanceWalletsDbContext>, ISufiFinanceWalletsDbContext
{
    public DbSet<Wallet> Wallets { get; set; } = null!;
    public DbSet<WalletEntry> WalletEntries { get; set; } = null!;
    public DbSet<FundReservation> FundReservations { get; set; } = null!;
    public DbSet<AiCreditLedger> AiCreditLedgers { get; set; } = null!;
    public DbSet<AiCreditLedgerEntry> AiCreditLedgerEntries { get; set; } = null!;

    public SufiFinanceWalletsDbContext(DbContextOptions<SufiFinanceWalletsDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ConfigureSufiFinanceWallets();
    }
}
