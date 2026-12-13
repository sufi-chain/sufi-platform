using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates.MongoDB;
using Volo.Abp.Data;
using Volo.Abp.Modularity;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates;

[DependsOn(
    typeof(SufiFinanceExchangeRatesDomainModule),
    typeof(SufiFinanceMongoDBModule),
    typeof(AbpMongoDbModule)
)]
public class SufiFinanceExchangeRatesMongoDBModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddMongoDbContext<SufiFinanceExchangeRatesMongoDbContext>(options =>
        {
            options.AddDefaultRepositories();
            options.AddRepository<ExchangeRate, MongoExchangeRateRepository>();
            options.AddRepository<ExchangeProviderConfig, MongoExchangeProviderConfigRepository>();
            options.AddRepository<ConversionQuote, MongoConversionQuoteRepository>();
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
