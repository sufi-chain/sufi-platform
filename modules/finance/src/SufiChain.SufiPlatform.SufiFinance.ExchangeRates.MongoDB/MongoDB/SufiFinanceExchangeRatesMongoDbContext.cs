using MongoDB.Driver;
using Volo.Abp.Data;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates.MongoDB;

[ConnectionStringName(SufiFinanceExchangeRatesDbProperties.ConnectionStringName)]
public class SufiFinanceExchangeRatesMongoDbContext
    : AbpMongoDbContext, ISufiFinanceExchangeRatesMongoDbContext
{
    public IMongoCollection<ExchangeRate> ExchangeRates => Collection<ExchangeRate>();
    public IMongoCollection<ExchangeProviderConfig> ExchangeProviderConfigs => Collection<ExchangeProviderConfig>();
    public IMongoCollection<ConversionQuote> ConversionQuotes => Collection<ConversionQuote>();

    protected override void CreateModel(IMongoModelBuilder modelBuilder)
    {
        base.CreateModel(modelBuilder);
        modelBuilder.ConfigureSufiFinanceExchangeRates();
    }
}
