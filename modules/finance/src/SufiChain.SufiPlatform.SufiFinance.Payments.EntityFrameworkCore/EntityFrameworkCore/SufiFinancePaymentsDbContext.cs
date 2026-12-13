using Microsoft.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.EntityFrameworkCore;

[ConnectionStringName(SufiFinancePaymentsDbProperties.ConnectionStringName)]
public class SufiFinancePaymentsDbContext
    : AbpDbContext<SufiFinancePaymentsDbContext>, ISufiFinancePaymentsDbContext
{
    public DbSet<PaymentRequest> PaymentRequests { get; set; } = null!;
    public DbSet<PaymentAttempt> PaymentAttempts { get; set; } = null!;
    public DbSet<GatewayConfig> GatewayConfigs { get; set; } = null!;
    public DbSet<EfCorePaymentTrackingNumberSequence> PaymentTrackingNumberSequences { get; set; } = null!;
    public DbSet<ZarinPalReconciliationRun> ZarinPalReconciliationRuns { get; set; } = null!;
    public DbSet<ZarinPalReconciliationItem> ZarinPalReconciliationItems { get; set; } = null!;

    public SufiFinancePaymentsDbContext(DbContextOptions<SufiFinancePaymentsDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ConfigureSufiFinancePayments();
    }
}
