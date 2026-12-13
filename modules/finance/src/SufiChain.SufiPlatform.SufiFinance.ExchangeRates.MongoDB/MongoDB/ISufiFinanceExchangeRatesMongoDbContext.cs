using MongoDB.Driver;
using Volo.Abp.Data;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates.MongoDB;

[ConnectionStringName(SufiFinanceExchangeRatesDbProperties.ConnectionStringName)]
public interface ISufiFinanceExchangeRatesMongoDbContext : IAbpMongoDbContext
{
    IMongoCollection<ExchangeRate> ExchangeRates { get; }
    IMongoCollection<ExchangeProviderConfig> ExchangeProviderConfigs { get; }
    IMongoCollection<ConversionQuote> ConversionQuotes { get; }
}
