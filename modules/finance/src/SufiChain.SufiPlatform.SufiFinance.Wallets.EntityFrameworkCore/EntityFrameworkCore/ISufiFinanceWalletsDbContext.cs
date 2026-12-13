using Microsoft.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets.EntityFrameworkCore;

[ConnectionStringName(SufiFinanceWalletsDbProperties.ConnectionStringName)]
public interface ISufiFinanceWalletsDbContext : IEfCoreDbContext
{
    DbSet<Wallet> Wallets { get; }
    DbSet<WalletEntry> WalletEntries { get; }
    DbSet<FundReservation> FundReservations { get; }
    DbSet<AiCreditLedger> AiCreditLedgers { get; }
    DbSet<AiCreditLedgerEntry> AiCreditLedgerEntries { get; }
}
