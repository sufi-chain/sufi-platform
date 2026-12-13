using MongoDB.Driver;
using Volo.Abp.Data;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets.MongoDB;

[ConnectionStringName(SufiFinanceWalletsDbProperties.ConnectionStringName)]
public interface ISufiFinanceWalletsMongoDbContext : IAbpMongoDbContext
{
    IMongoCollection<Wallet> Wallets { get; }

    IMongoCollection<AiCreditLedger> AiCreditLedgers { get; }

    IMongoCollection<AiCreditLedgerEntry> AiCreditLedgerEntries { get; }
}
