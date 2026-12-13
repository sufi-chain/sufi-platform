using Microsoft.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates.EntityFrameworkCore;

[ConnectionStringName(SufiFinanceExchangeRatesDbProperties.ConnectionStringName)]
public class SufiFinanceExchangeRatesDbContext
    : AbpDbContext<SufiFinanceExchangeRatesDbContext>, ISufiFinanceExchangeRatesDbContext
{
    public DbSet<ExchangeRate> ExchangeRates { get; set; } = null!;
    public DbSet<ExchangeProviderConfig> ExchangeProviderConfigs { get; set; } = null!;
    public DbSet<ConversionQuote> ConversionQuotes { get; set; } = null!;

    public SufiFinanceExchangeRatesDbContext(DbContextOptions<SufiFinanceExchangeRatesDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ConfigureSufiFinanceExchangeRates();
    }
}
