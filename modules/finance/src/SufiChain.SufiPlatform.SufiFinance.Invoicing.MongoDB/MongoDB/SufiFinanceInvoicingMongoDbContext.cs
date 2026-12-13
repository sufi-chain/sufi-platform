using MongoDB.Driver;
using Volo.Abp.Data;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing.MongoDB;

[ConnectionStringName(SufiFinanceInvoicingDbProperties.ConnectionStringName)]
public class SufiFinanceInvoicingMongoDbContext
    : AbpMongoDbContext, ISufiFinanceInvoicingMongoDbContext
{
    public IMongoCollection<Invoice> Invoices => Collection<Invoice>();

    protected override void CreateModel(IMongoModelBuilder modelBuilder)
    {
        base.CreateModel(modelBuilder);
        modelBuilder.ConfigureSufiFinanceInvoicing();
    }
}
