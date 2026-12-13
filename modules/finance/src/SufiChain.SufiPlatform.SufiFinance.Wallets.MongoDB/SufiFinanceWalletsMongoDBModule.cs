using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiFinance.Wallets.MongoDB;
using Volo.Abp.Data;
using Volo.Abp.Modularity;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

[DependsOn(
    typeof(SufiFinanceWalletsDomainModule),
    typeof(SufiFinanceMongoDBModule),
    typeof(AbpMongoDbModule)
)]
public class SufiFinanceWalletsMongoDBModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddMongoDbContext<SufiFinanceWalletsMongoDbContext>(options =>
        {
            options.AddDefaultRepositories();
            options.AddRepository<Wallet, MongoWalletRepository>();
            options.AddRepository<AiCreditLedger, MongoAiCreditLedgerRepository>();
            options.AddRepository<AiCreditLedgerEntry, MongoAiCreditLedgerEntryRepository>();
        });

        Configure<AbpDbConnectionOptions>(options =>
        {
            options.Databases.Configure(SufiFinanceWalletsDbProperties.ConnectionStringName, database =>
            {
                database.IsUsedByTenants = true;
            });
        });
    }
}
