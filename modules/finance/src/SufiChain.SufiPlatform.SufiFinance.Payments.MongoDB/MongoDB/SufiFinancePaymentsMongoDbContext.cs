using MongoDB.Driver;
using Volo.Abp.Data;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.MongoDB;

[ConnectionStringName(SufiFinancePaymentsDbProperties.ConnectionStringName)]
public class SufiFinancePaymentsMongoDbContext
    : AbpMongoDbContext, ISufiFinancePaymentsMongoDbContext
{
    public IMongoCollection<PaymentRequest> PaymentRequests => Collection<PaymentRequest>();
    public IMongoCollection<GatewayConfig> GatewayConfigs => Collection<GatewayConfig>();
    public IMongoCollection<MongoPaymentTrackingNumberSequence> PaymentTrackingNumberSequences =>
        Collection<MongoPaymentTrackingNumberSequence>();
    public IMongoCollection<ZarinPalReconciliationRun> ZarinPalReconciliationRuns => Collection<ZarinPalReconciliationRun>();

    protected override void CreateModel(IMongoModelBuilder modelBuilder)
    {
        base.CreateModel(modelBuilder);
        modelBuilder.ConfigureSufiFinancePayments();
    }
}
