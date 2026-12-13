using Microsoft.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing.EntityFrameworkCore;

[ConnectionStringName(SufiFinanceInvoicingDbProperties.ConnectionStringName)]
public interface ISufiFinanceInvoicingDbContext : IEfCoreDbContext
{
    DbSet<Invoice> Invoices { get; }
    DbSet<InvoiceLineItem> InvoiceLineItems { get; }
    DbSet<InvoicePaymentAttempt> InvoicePaymentAttempts { get; }
}
