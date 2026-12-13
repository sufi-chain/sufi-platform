using Microsoft.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.EntityFrameworkCore;

[ConnectionStringName(SufiFinancePaymentsDbProperties.ConnectionStringName)]
public interface ISufiFinancePaymentsDbContext : IEfCoreDbContext
{
    DbSet<PaymentRequest> PaymentRequests { get; }
    DbSet<PaymentAttempt> PaymentAttempts { get; }
    DbSet<GatewayConfig> GatewayConfigs { get; }
    DbSet<EfCorePaymentTrackingNumberSequence> PaymentTrackingNumberSequences { get; }
    DbSet<ZarinPalReconciliationRun> ZarinPalReconciliationRuns { get; }
    DbSet<ZarinPalReconciliationItem> ZarinPalReconciliationItems { get; }
}
