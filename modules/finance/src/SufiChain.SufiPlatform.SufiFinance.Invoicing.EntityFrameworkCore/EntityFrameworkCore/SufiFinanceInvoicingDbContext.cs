using Microsoft.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing.EntityFrameworkCore;

[ConnectionStringName(SufiFinanceInvoicingDbProperties.ConnectionStringName)]
public class SufiFinanceInvoicingDbContext
    : AbpDbContext<SufiFinanceInvoicingDbContext>, ISufiFinanceInvoicingDbContext
{
    public DbSet<Invoice> Invoices { get; set; } = null!;
    public DbSet<InvoiceLineItem> InvoiceLineItems { get; set; } = null!;
    public DbSet<InvoicePaymentAttempt> InvoicePaymentAttempts { get; set; } = null!;

    public SufiFinanceInvoicingDbContext(DbContextOptions<SufiFinanceInvoicingDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ConfigureSufiFinanceInvoicing();
    }
}
