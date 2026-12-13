using MongoDB.Driver;
using Volo.Abp.Data;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing.MongoDB;

[ConnectionStringName(SufiFinanceInvoicingDbProperties.ConnectionStringName)]
public interface ISufiFinanceInvoicingMongoDbContext : IAbpMongoDbContext
{
    IMongoCollection<Invoice> Invoices { get; }
}
