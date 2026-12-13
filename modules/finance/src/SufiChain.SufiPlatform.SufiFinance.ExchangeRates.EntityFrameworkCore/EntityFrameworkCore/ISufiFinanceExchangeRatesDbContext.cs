using Microsoft.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates.EntityFrameworkCore;

[ConnectionStringName(SufiFinanceExchangeRatesDbProperties.ConnectionStringName)]
public interface ISufiFinanceExchangeRatesDbContext : IEfCoreDbContext
{
    DbSet<ExchangeRate> ExchangeRates { get; }
    DbSet<ExchangeProviderConfig> ExchangeProviderConfigs { get; }
    DbSet<ConversionQuote> ConversionQuotes { get; }
}
