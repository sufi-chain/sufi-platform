using Microsoft.EntityFrameworkCore;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing.EntityFrameworkCore;

public static class SufiFinanceInvoicingDbContextModelCreatingExtensions
{
    public static void ConfigureSufiFinanceInvoicing(this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<Invoice>(entity =>
        {
            entity.ToTable(
                SufiFinanceInvoicingDbProperties.DbTablePrefix + "Invoices",
                SufiFinanceInvoicingDbProperties.DbSchema);
            entity.ConfigureByConvention();

            entity.Property(invoice => invoice.InvoiceNumber).IsRequired().HasMaxLength(SufiFinanceInvoicingConsts.InvoiceNumberLength);
            entity.Property(invoice => invoice.CurrencyCode).IsRequired().HasMaxLength(SufiFinanceInvoicingConsts.CurrencyCodeLength);
            entity.Property(invoice => invoice.Description).IsRequired().HasMaxLength(SufiFinanceInvoicingConsts.DescriptionLength);
            entity.Property(invoice => invoice.Notes).HasMaxLength(SufiFinanceInvoicingConsts.NotesLength);
            entity.Property(invoice => invoice.ExternalReference).HasMaxLength(SufiFinanceInvoicingConsts.ExternalReferenceLength);
            entity.Property(invoice => invoice.TerminalReason).HasMaxLength(SufiFinanceInvoicingConsts.ReasonLength);
            entity.Property(invoice => invoice.RefundDue).HasDefaultValue(false);
            entity.Property(invoice => invoice.OrphanedPaymentAmount).HasPrecision(28, 8);
            entity.Property(invoice => invoice.Subtotal).HasPrecision(28, 8);
            entity.Property(invoice => invoice.TaxAmount).HasPrecision(28, 8);
            entity.Property(invoice => invoice.TotalAmount).HasPrecision(28, 8);
            entity.Property(invoice => invoice.VatEnabledAtIssue);
            entity.Property(invoice => invoice.VatPercentAtIssue).HasPrecision(18, 8);
            entity.Property(invoice => invoice.ConcurrencyStamp).IsConcurrencyToken();

            entity.HasIndex(invoice => new { invoice.TenantId, invoice.InvoiceNumber })
                
                .IsUniqueForActiveRows(builder);
            entity.HasIndex(invoice => new { invoice.TenantId, invoice.CustomerUserId, invoice.Status });
            entity.HasIndex(invoice => new { invoice.TenantId, invoice.Status, invoice.DueDate });
            entity.HasIndex(invoice => invoice.PaymentRequestId);
            entity.HasIndex(invoice => new { invoice.TenantId, invoice.ExternalReference })
                
                .IsUniqueWhere(builder, SufiIndexRule.IsNotNull("ExternalReference"), SufiIndexRule.ActiveRows);

            entity.HasMany(invoice => invoice.LineItems)
                .WithOne()
                .HasForeignKey(line => line.InvoiceId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.Navigation(invoice => invoice.LineItems).UsePropertyAccessMode(PropertyAccessMode.Field);

            entity.HasMany(invoice => invoice.PaymentAttempts)
                .WithOne()
                .HasForeignKey(attempt => attempt.InvoiceId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.Navigation(invoice => invoice.PaymentAttempts).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        builder.Entity<InvoiceLineItem>(entity =>
        {
            entity.ToTable(
                SufiFinanceInvoicingDbProperties.DbTablePrefix + "InvoiceLineItems",
                SufiFinanceInvoicingDbProperties.DbSchema);
            entity.ConfigureByConvention();

            entity.Property(line => line.Description).IsRequired().HasMaxLength(SufiFinanceInvoicingConsts.DescriptionLength);
            entity.Property(line => line.Quantity).HasPrecision(28, 8);
            entity.Property(line => line.UnitPrice).HasPrecision(28, 8);
            entity.Property(line => line.TaxRate).HasPrecision(18, 8);
            entity.Property(line => line.Subtotal).HasPrecision(28, 8);
            entity.Property(line => line.TaxAmount).HasPrecision(28, 8);
            entity.Property(line => line.TotalAmount).HasPrecision(28, 8);
            entity.Property(line => line.ProductCode).HasMaxLength(SufiFinanceInvoicingConsts.ProductCodeLength);
            entity.Property(line => line.Unit).HasMaxLength(SufiFinanceInvoicingConsts.UnitLength);
            entity.Property(line => line.OriginalCurrencyCode).HasMaxLength(SufiFinanceInvoicingConsts.CurrencyCodeLength);
            entity.Property(line => line.OriginalUnitPrice).HasPrecision(28, 8);
            entity.Property(line => line.FxRate).HasPrecision(28, 12);

            entity.HasIndex(line => new { line.InvoiceId, line.SortOrder });
        });

        builder.Entity<InvoicePaymentAttempt>(entity =>
        {
            entity.ToTable(
                SufiFinanceInvoicingDbProperties.DbTablePrefix + "InvoicePaymentAttempts",
                SufiFinanceInvoicingDbProperties.DbSchema);
            entity.ConfigureByConvention();

            entity.Property(attempt => attempt.IdempotencyKey).IsRequired().HasMaxLength(SufiFinanceInvoicingConsts.IdempotencyKeyLength);
            entity.Property(attempt => attempt.ProviderKey).HasMaxLength(SufiFinanceInvoicingConsts.ProductCodeLength);
            entity.Property(attempt => attempt.FailureReason).HasMaxLength(SufiFinanceInvoicingConsts.ReasonLength);
            entity.Property(attempt => attempt.FxRate).HasPrecision(28, 12);
            entity.Property(attempt => attempt.OriginalCurrencyCode).HasMaxLength(SufiFinanceInvoicingConsts.CurrencyCodeLength);
            entity.Property(attempt => attempt.OriginalAmount).HasPrecision(28, 8);
            entity.Property(attempt => attempt.SettledAmount).HasPrecision(28, 8);

            entity.HasIndex(attempt => new { attempt.InvoiceId, attempt.IdempotencyKey }).IsUnique();
            entity.HasIndex(attempt => attempt.PaymentRequestId);
            entity.HasIndex(attempt => attempt.WalletEntryId);
        });
    }
}
