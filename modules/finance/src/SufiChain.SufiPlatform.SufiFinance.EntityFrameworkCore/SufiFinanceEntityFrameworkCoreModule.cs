using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.EventBus;
using SufiChain.SufiPlatform.SufiFinance.Accounting;
using SufiChain.SufiPlatform.SufiFinance.Currencies;
using SufiChain.SufiPlatform.SufiFinance.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiFinance.EntityFrameworkCore.Eventing;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiFinance;

[DependsOn(
    typeof(SufiFinanceDomainModule),
    typeof(AbpEntityFrameworkCoreModule))]
public class SufiFinanceEntityFrameworkCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<SufiFinanceDbContext>(options =>
        {
            options.AddDefaultRepositories();
            options.AddRepository<Currency, EfCoreSufiFinanceCurrencyRepository>();
            options.AddRepository<ChartOfAccounts, EfCoreChartOfAccountsRepository>();
            options.AddRepository<Dimension, EfCoreDimensionRepository>();
            options.AddRepository<FiscalYear, EfCoreFiscalYearRepository>();
            options.AddRepository<Journal, EfCoreJournalRepository>();
            options.AddRepository<JournalEntry, EfCoreJournalEntryRepository>();
            options.AddRepository<PostingRule, EfCorePostingRuleRepository>();
        });

        context.Services.AddTransient<IGeneralLedgerRepository, EfCoreGeneralLedgerRepository>();
        context.Services.AddTransient<IEventInboxStore, EfCoreEventInboxStore>();
    }
}
