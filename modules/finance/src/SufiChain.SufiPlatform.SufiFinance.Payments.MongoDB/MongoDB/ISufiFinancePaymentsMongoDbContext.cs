using MongoDB.Driver;
using Volo.Abp.Data;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.MongoDB;

[ConnectionStringName(SufiFinancePaymentsDbProperties.ConnectionStringName)]
public interface ISufiFinancePaymentsMongoDbContext : IAbpMongoDbContext
{
    IMongoCollection<PaymentRequest> PaymentRequests { get; }
    IMongoCollection<GatewayConfig> GatewayConfigs { get; }
    IMongoCollection<MongoPaymentTrackingNumberSequence> PaymentTrackingNumberSequences { get; }
    IMongoCollection<ZarinPalReconciliationRun> ZarinPalReconciliationRuns { get; }
}
