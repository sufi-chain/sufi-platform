using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using System.Text.Json;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.EntityFrameworkCore;

public static class SufiFinancePaymentsDbContextModelCreatingExtensions
{
    public static void ConfigureSufiFinancePayments(this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<PaymentRequest>(entity =>
        {
            entity.ToTable(
                SufiFinancePaymentsDbProperties.DbTablePrefix + "PaymentRequests",
                SufiFinancePaymentsDbProperties.DbSchema);
            entity.ConfigureByConvention();

            entity.Property(payment => payment.Amount).HasPrecision(28, 12);
            entity.Property(payment => payment.CurrencyCode)
                .IsRequired()
                .HasMaxLength(SufiFinancePaymentsConsts.CurrencyCodeLength);
            entity.Property(payment => payment.ProviderKey)
                .IsRequired()
                .HasMaxLength(SufiFinancePaymentsConsts.ProviderKeyLength);
            entity.Property(payment => payment.IdempotencyKey)
                .HasMaxLength(SufiFinancePaymentsConsts.IdempotencyKeyLength);
            entity.Property(payment => payment.LinkedEntityType)
                .HasMaxLength(SufiFinancePaymentsConsts.LinkedEntityTypeLength);
            entity.Property(payment => payment.CallbackToken)
                .HasMaxLength(SufiFinancePaymentsConsts.CallbackTokenLength);
            entity.Property(payment => payment.PublicOrigin)
                .HasMaxLength(SufiFinancePaymentsConsts.PublicOriginLength);
            entity.Property(payment => payment.GatewayReference)
                .HasMaxLength(SufiFinancePaymentsConsts.GatewayReferenceLength);
            entity.Property(payment => payment.ProviderReference)
                .HasMaxLength(SufiFinancePaymentsConsts.ProviderReferenceLength);
            entity.Property(payment => payment.CardHash)
                .HasMaxLength(SufiFinancePaymentsConsts.CardHashLength);
            entity.Property(payment => payment.MaskedCardPan)
                .HasMaxLength(SufiFinancePaymentsConsts.MaskedCardPanLength);
            entity.Property(payment => payment.FailureReason)
                .HasMaxLength(SufiFinancePaymentsConsts.FailureReasonLength);
            entity.Property(payment => payment.PayerRedirectUri)
                .HasMaxLength(SufiFinancePaymentsConsts.RedirectUriLength);
            entity.Property(payment => payment.ManualTransferReference)
                .HasMaxLength(SufiFinancePaymentsConsts.ManualTransferReferenceLength);
            entity.Property(payment => payment.ManualReceiptNote)
                .HasMaxLength(SufiFinancePaymentsConsts.ManualReceiptNoteLength);
            entity.Property(payment => payment.ConcurrencyStamp)
                .IsConcurrencyToken();

            entity.HasIndex(payment => new { payment.TenantId, payment.TrackingNumber })
                
                .IsUniqueForActiveRows(builder);
            entity.HasIndex(payment => new { payment.TenantId, payment.CallbackToken })
                
                .IsUniqueWhere(builder, SufiIndexRule.IsNotNull("TenantId"), SufiIndexRule.IsNotNull("CallbackToken"), SufiIndexRule.ActiveRows);
            entity.HasIndex(payment => payment.CallbackToken)
                
                .IsUniqueWhere(builder, SufiIndexRule.IsNotNull("CallbackToken"), SufiIndexRule.ActiveRows)
                .HasDatabaseName("IX_SufiFinance_PaymentRequests_CallbackToken");
            entity.HasIndex(payment => new { payment.TenantId, payment.IdempotencyKey })
                
                .IsUniqueWhere(builder, SufiIndexRule.IsNotNull("IdempotencyKey"), SufiIndexRule.ActiveRows);
            entity.HasIndex(payment => new { payment.TenantId, payment.GatewayConfigId });
            entity.HasIndex(payment => new { payment.TenantId, payment.ProviderKey });
            entity.HasIndex(payment => new { payment.TenantId, payment.ProviderKey, payment.GatewayReference });
            entity.HasIndex(payment => new { payment.ProviderKey, payment.GatewayReference })
                
                .IsUniqueWhere(builder, SufiIndexRule.IsNotNull("GatewayReference"), SufiIndexRule.ActiveRows)
                .HasDatabaseName("IX_SufiFinance_PaymentRequests_ProviderKey_GatewayReference");
            entity.HasIndex(payment => new { payment.ProviderKey, payment.ProviderReference })
                
                .IsUniqueWhere(builder, SufiIndexRule.IsNotNull("ProviderReference"), SufiIndexRule.ActiveRows)
                .HasDatabaseName("IX_SufiFinance_PaymentRequests_ProviderKey_ProviderReference");
            entity.HasIndex(payment => new { payment.TenantId, payment.Status, payment.ExpiresAt });
            entity.HasIndex(payment => new { payment.TenantId, payment.LinkedEntityType, payment.LinkedEntityId });

            entity.HasMany(payment => payment.Attempts)
                .WithOne()
                .HasForeignKey("PaymentRequestId")
                .OnDelete(DeleteBehavior.Cascade);
            entity.Navigation(payment => payment.Attempts)
                .UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        builder.Entity<PaymentAttempt>(entity =>
        {
            entity.ToTable(
                SufiFinancePaymentsDbProperties.DbTablePrefix + "PaymentAttempts",
                SufiFinancePaymentsDbProperties.DbSchema);
            entity.ConfigureByConvention();

            entity.Property(attempt => attempt.RequestSnapshot)
                .IsRequired()
                .HasMaxLength(SufiFinancePaymentsConsts.SnapshotLength);
            entity.Property(attempt => attempt.ResponseSnapshot)
                .IsRequired()
                .HasMaxLength(SufiFinancePaymentsConsts.SnapshotLength);
            entity.Property(attempt => attempt.ProviderCode)
                .HasMaxLength(SufiFinancePaymentsConsts.ProviderCodeLength);
            entity.Property(attempt => attempt.ProviderReference)
                .HasMaxLength(SufiFinancePaymentsConsts.ProviderReferenceLength);

            entity.HasIndex("PaymentRequestId", nameof(PaymentAttempt.OccurredAt));
        });

        builder.Entity<GatewayConfig>(entity =>
        {
            entity.ToTable(
                SufiFinancePaymentsDbProperties.DbTablePrefix + "GatewayConfigs",
                SufiFinancePaymentsDbProperties.DbSchema);
            entity.ConfigureByConvention();

            entity.Property(gateway => gateway.Name)
                .IsRequired()
                .HasMaxLength(SufiFinancePaymentsConsts.GatewayNameLength);
            entity.Property(gateway => gateway.ProviderKey)
                .IsRequired()
                .HasMaxLength(SufiFinancePaymentsConsts.ProviderKeyLength);
            entity.Ignore(gateway => gateway.Parameters);
            entity.Ignore(gateway => gateway.SupportedCurrencyCodes);
            entity.Property<Dictionary<string, string>>("_parameters")
                .HasColumnName("Parameters")
                .HasConversion(
                    value => JsonSerializer.Serialize(value, JsonSerializerOptions.Default),
                    value => JsonSerializer.Deserialize<Dictionary<string, string>>(
                        value,
                        JsonSerializerOptions.Default) ?? new Dictionary<string, string>())
                .Metadata.SetValueComparer(new ValueComparer<Dictionary<string, string>>(
                    (left, right) => ReferenceEquals(left, right) ||
                        (left != null && right != null && left.OrderBy(item => item.Key).SequenceEqual(right.OrderBy(item => item.Key))),
                    value => value.Aggregate(0, (hash, item) => HashCode.Combine(hash, item.Key, item.Value)),
                    value => new Dictionary<string, string>(value, StringComparer.OrdinalIgnoreCase)));
            entity.Property<List<string>>("_supportedCurrencyCodes")
                .HasColumnName("SupportedCurrencyCodes")
                .HasConversion(
                    value => JsonSerializer.Serialize(value, JsonSerializerOptions.Default),
                    value => JsonSerializer.Deserialize<List<string>>(value, JsonSerializerOptions.Default) ?? new List<string>())
                .Metadata.SetValueComparer(new ValueComparer<List<string>>(
                    (left, right) => ReferenceEquals(left, right) ||
                        (left != null && right != null && left.SequenceEqual(right)),
                    value => value.Aggregate(0, HashCode.Combine),
                    value => value.ToList()));
            entity.Property(gateway => gateway.ConcurrencyStamp)
                .IsConcurrencyToken();

            entity.HasIndex(gateway => new { gateway.TenantId, gateway.ProviderKey });
            entity.HasIndex(gateway => new { gateway.TenantId, gateway.IsActive, gateway.SortOrder });
            entity.HasIndex(gateway => new { gateway.TenantId, gateway.Environment, gateway.IsActive });
        });

        builder.Entity<PaymentReconciliationRun>(entity =>
        {
            entity.ToTable(
                SufiFinancePaymentsDbProperties.DbTablePrefix + "ReconciliationRuns",
                SufiFinancePaymentsDbProperties.DbSchema);
            entity.ConfigureByConvention();
            entity.Property(run => run.ReportDay)
                .IsRequired()
                .HasMaxLength(PaymentReconciliationRun.ReportDayLength);
            entity.Property(run => run.FailureReason)
                .HasMaxLength(SufiFinancePaymentsConsts.FailureReasonLength);
            entity.HasIndex(run => new { run.TenantId, run.GatewayConfigId, run.ReportDay })
                
                .IsUniqueForActiveRows(builder);
            entity.HasMany(run => run.Items)
                .WithOne()
                .HasForeignKey(item => item.RunId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.Navigation(run => run.Items)
                .UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        builder.Entity<PaymentReconciliationItem>(entity =>
        {
            entity.ToTable(
                SufiFinancePaymentsDbProperties.DbTablePrefix + "ReconciliationItems",
                SufiFinancePaymentsDbProperties.DbSchema);
            entity.ConfigureByConvention();
            entity.Property(item => item.GatewayReference)
                .HasMaxLength(SufiFinancePaymentsConsts.GatewayReferenceLength);
            entity.Property(item => item.ReferenceId)
                .HasMaxLength(SufiFinancePaymentsConsts.ProviderReferenceLength);
            entity.Property(item => item.ProviderAmount).HasPrecision(28, 12);
            entity.Property(item => item.OurAmount).HasPrecision(28, 12);
            entity.Property(item => item.CurrencyCode)
                .HasMaxLength(SufiFinancePaymentsConsts.CurrencyCodeLength);
            entity.Property(item => item.Note)
                .HasMaxLength(SufiFinancePaymentsConsts.FailureReasonLength);
            entity.HasIndex(item => item.RunId);
        });

        builder.Entity<EfCorePaymentTrackingNumberSequence>(entity =>
        {
            entity.ToTable(
                SufiFinancePaymentsDbProperties.DbTablePrefix + "TrackingNumberSequences",
                SufiFinancePaymentsDbProperties.DbSchema);
            entity.ConfigureByConvention();

            entity.Property(sequence => sequence.LastNumber).IsRequired().IsConcurrencyToken();
            entity.HasIndex(sequence => sequence.TenantId).IsUnique();
        });
    }
}
