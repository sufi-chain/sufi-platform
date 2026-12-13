using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates;

[DependsOn(
    typeof(SufiFinanceExchangeRatesDomainModule),
    typeof(SufiFinanceEntityFrameworkCoreModule),
    typeof(AbpEntityFrameworkCoreModule)
)]
public class SufiFinanceExchangeRatesEntityFrameworkCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<SufiFinanceExchangeRatesDbContext>(options =>
        {
            options.AddDefaultRepositories<ISufiFinanceExchangeRatesDbContext>();
            options.AddRepository<ExchangeRate, EfCoreExchangeRateRepository>();
            options.AddRepository<ExchangeProviderConfig, EfCoreExchangeProviderConfigRepository>();
            options.AddRepository<ConversionQuote, EfCoreConversionQuoteRepository>();
        });

        Configure<AbpDbConnectionOptions>(options =>
        {
            options.Databases.Configure(SufiFinanceExchangeRatesDbProperties.ConnectionStringName, database =>
            {
                database.IsUsedByTenants = true;
            });
        });
    }
}
