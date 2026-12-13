using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiFinance.Accounting;
using SufiChain.SufiPlatform.SufiFinance.Currencies;
using SufiChain.SufiPlatform.SufiFinance.MongoDB;
using Volo.Abp.Modularity;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiFinance;

[DependsOn(
    typeof(SufiFinanceDomainModule),
    typeof(AbpMongoDbModule))]
public class SufiFinanceMongoDBModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddMongoDbContext<SufiFinanceMongoDbContext>(options =>
        {
            options.AddDefaultRepositories();
            options.AddRepository<Currency, MongoSufiFinanceCurrencyRepository>();
            options.AddRepository<ChartOfAccounts, MongoChartOfAccountsRepository>();
            options.AddRepository<Dimension, MongoDimensionRepository>();
            options.AddRepository<FiscalYear, MongoFiscalYearRepository>();
            options.AddRepository<Journal, MongoJournalRepository>();
            options.AddRepository<JournalEntry, MongoJournalEntryRepository>();
            options.AddRepository<PostingRule, MongoPostingRuleRepository>();
        });

        context.Services.AddTransient<IGeneralLedgerRepository, MongoGeneralLedgerRepository>();
    }
}
