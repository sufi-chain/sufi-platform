using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiFinance.Wallets.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

[DependsOn(
    typeof(SufiFinanceWalletsDomainModule),
    typeof(SufiFinanceEntityFrameworkCoreModule),
    typeof(AbpEntityFrameworkCoreModule)
)]
public class SufiFinanceWalletsEntityFrameworkCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<SufiFinanceWalletsDbContext>(options =>
        {
            options.AddDefaultRepositories<ISufiFinanceWalletsDbContext>();
            options.AddRepository<Wallet, EfCoreWalletRepository>();
            options.AddRepository<AiCreditLedger, EfCoreAiCreditLedgerRepository>();
            options.AddRepository<AiCreditLedgerEntry, EfCoreAiCreditLedgerEntryRepository>();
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
