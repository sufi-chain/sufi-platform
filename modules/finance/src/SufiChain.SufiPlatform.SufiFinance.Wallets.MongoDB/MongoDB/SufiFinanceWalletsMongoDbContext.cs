using MongoDB.Driver;
using Volo.Abp.Data;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets.MongoDB;

[ConnectionStringName(SufiFinanceWalletsDbProperties.ConnectionStringName)]
public class SufiFinanceWalletsMongoDbContext
    : AbpMongoDbContext, ISufiFinanceWalletsMongoDbContext
{
    public IMongoCollection<Wallet> Wallets => Collection<Wallet>();

    public IMongoCollection<AiCreditLedger> AiCreditLedgers => Collection<AiCreditLedger>();

    public IMongoCollection<AiCreditLedgerEntry> AiCreditLedgerEntries => Collection<AiCreditLedgerEntry>();

    protected override void CreateModel(IMongoModelBuilder modelBuilder)
    {
        base.CreateModel(modelBuilder);
        modelBuilder.ConfigureSufiFinanceWallets();
    }
}
