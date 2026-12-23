using Microsoft.EntityFrameworkCore;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets.EntityFrameworkCore;

public static class SufiFinanceWalletsDbContextModelCreatingExtensions
{
    public static void ConfigureSufiFinanceWallets(this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<Wallet>(entity =>
        {
            entity.ToTable(
                SufiFinanceWalletsDbProperties.DbTablePrefix + "Wallets",
                SufiFinanceWalletsDbProperties.DbSchema);
            entity.ConfigureByConvention();

            entity.Property(wallet => wallet.OwnerType).IsRequired().HasMaxLength(SufiFinanceWalletsConsts.OwnerTypeLength);
            entity.Property(wallet => wallet.OwnerId).IsRequired().HasMaxLength(SufiFinanceWalletsConsts.OwnerIdLength);
            entity.Property(wallet => wallet.CurrencyCode).IsRequired().HasMaxLength(SufiFinanceWalletsConsts.CurrencyCodeLength);
            entity.Property(wallet => wallet.Balance).HasPrecision(28, 12);
            entity.Property(wallet => wallet.ReservedAmount).HasPrecision(28, 12);
            entity.Property(wallet => wallet.ConcurrencyStamp).IsConcurrencyToken();

            entity.HasIndex(wallet => new
            {
                wallet.TenantId,
                wallet.OwnerType,
                wallet.OwnerId,
                wallet.CurrencyCode
            }).IsUnique()
                .HasFilter("[IsDeleted] = 0");
            entity.HasIndex(wallet => new { wallet.TenantId, wallet.Status });

            entity.HasMany(wallet => wallet.Entries)
                .WithOne()
                .HasForeignKey(entry => entry.WalletId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.Navigation(wallet => wallet.Entries).UsePropertyAccessMode(PropertyAccessMode.Field);
            entity.HasMany(wallet => wallet.Reservations)
                .WithOne()
                .HasForeignKey(reservation => reservation.WalletId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.Navigation(wallet => wallet.Reservations).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        builder.Entity<WalletEntry>(entity =>
        {
            entity.ToTable(
                SufiFinanceWalletsDbProperties.DbTablePrefix + "WalletEntries",
                SufiFinanceWalletsDbProperties.DbSchema);
            entity.ConfigureByConvention();

            entity.Property(entry => entry.Amount).HasPrecision(28, 12);
            entity.Property(entry => entry.BalanceAfter).HasPrecision(28, 12);
            entity.Property(entry => entry.SourceType).IsRequired().HasMaxLength(SufiFinanceWalletsConsts.SourceTypeLength);
            entity.Property(entry => entry.SourceId).HasMaxLength(SufiFinanceWalletsConsts.SourceIdLength);
            entity.Property(entry => entry.IdempotencyKey).IsRequired().HasMaxLength(SufiFinanceWalletsConsts.IdempotencyKeyLength);
            entity.Property(entry => entry.Description).HasMaxLength(SufiFinanceWalletsConsts.DescriptionLength);

            entity.HasIndex(entry => new { entry.WalletId, entry.OccurredAt });
            entity.HasIndex(entry => new { entry.WalletId, entry.IdempotencyKey });
            entity.HasIndex(entry => new { entry.TenantId, entry.IdempotencyKey })
                .IsUnique()
                .HasFilter("[TenantId] IS NOT NULL");
            entity.HasIndex(entry => new { entry.WalletId, entry.SourceType, entry.SourceId });
            entity.HasIndex(entry => entry.ReservationId);
            entity.HasIndex(entry => entry.ReversalOfEntryId);
        });

        builder.Entity<FundReservation>(entity =>
        {
            entity.ToTable(
                SufiFinanceWalletsDbProperties.DbTablePrefix + "FundReservations",
                SufiFinanceWalletsDbProperties.DbSchema);
            entity.ConfigureByConvention();

            entity.Property(reservation => reservation.Amount).HasPrecision(28, 12);
            entity.Property(reservation => reservation.SettledAmount).HasPrecision(28, 12);
            entity.Property(reservation => reservation.SourceType).IsRequired().HasMaxLength(SufiFinanceWalletsConsts.SourceTypeLength);
            entity.Property(reservation => reservation.SourceId).HasMaxLength(SufiFinanceWalletsConsts.SourceIdLength);
            entity.Property(reservation => reservation.IdempotencyKey).IsRequired().HasMaxLength(SufiFinanceWalletsConsts.IdempotencyKeyLength);
            entity.Property(reservation => reservation.Reason).HasMaxLength(SufiFinanceWalletsConsts.ReasonLength);

            entity.HasIndex(reservation => new { reservation.WalletId, reservation.CreatedAt });
            entity.HasIndex(reservation => new { reservation.WalletId, reservation.IdempotencyKey });
            entity.HasIndex(reservation => new { reservation.TenantId, reservation.IdempotencyKey })
                .IsUnique()
                .HasFilter("[TenantId] IS NOT NULL");
            entity.HasIndex(reservation => new
            {
                reservation.WalletId,
                reservation.SourceType,
                reservation.SourceId
            });
            entity.HasIndex(reservation => new { reservation.Status, reservation.ExpiresAt });
        });

        builder.Entity<AiCreditLedger>(entity =>
        {
            entity.ToTable(
                SufiFinanceWalletsDbProperties.DbTablePrefix + "AiCreditLedgers",
                SufiFinanceWalletsDbProperties.DbSchema);
            entity.ConfigureByConvention();

            entity.Property(ledger => ledger.IncludedBalance).HasPrecision(AiCreditAmountPrecision, AiCreditAmountScale);
            entity.Property(ledger => ledger.PurchasedBalance).HasPrecision(AiCreditAmountPrecision, AiCreditAmountScale);
            entity.Property(ledger => ledger.ConcurrencyStamp).IsConcurrencyToken();

            entity.HasIndex(ledger => ledger.SubjectTenantId)
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");
            entity.HasIndex(ledger => ledger.PlanId);

            entity.HasMany(ledger => ledger.IncludedLots)
                .WithOne()
                .HasForeignKey(lot => lot.LedgerId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.Navigation(ledger => ledger.IncludedLots).UsePropertyAccessMode(PropertyAccessMode.Field);
            entity.Navigation(ledger => ledger.IncludedLots).AutoInclude();
        });

        builder.Entity<AiCreditIncludedLot>(entity =>
        {
            entity.ToTable(
                SufiFinanceWalletsDbProperties.DbTablePrefix + "AiCreditIncludedLots",
                SufiFinanceWalletsDbProperties.DbSchema);
            entity.ConfigureByConvention();

            entity.Property(lot => lot.Remaining).HasPrecision(AiCreditAmountPrecision, AiCreditAmountScale);

            entity.HasIndex(lot => lot.LedgerId);
        });

        builder.Entity<AiCreditLedgerEntry>(entity =>
        {
            entity.ToTable(
                SufiFinanceWalletsDbProperties.DbTablePrefix + "AiCreditLedgerEntries",
                SufiFinanceWalletsDbProperties.DbSchema);
            entity.ConfigureByConvention();

            entity.Property(entry => entry.IncludedAmount).HasPrecision(AiCreditAmountPrecision, AiCreditAmountScale);
            entity.Property(entry => entry.PurchasedAmount).HasPrecision(AiCreditAmountPrecision, AiCreditAmountScale);
            entity.Property(entry => entry.IncludedBalanceAfter).HasPrecision(AiCreditAmountPrecision, AiCreditAmountScale);
            entity.Property(entry => entry.PurchasedBalanceAfter).HasPrecision(AiCreditAmountPrecision, AiCreditAmountScale);
            entity.Property(entry => entry.SourceKey).IsRequired().HasMaxLength(SufiFinanceWalletsConsts.IdempotencyKeyLength);

            entity.HasOne<AiCreditLedger>()
                .WithMany()
                .HasForeignKey(entry => entry.LedgerId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(entry => new { entry.LedgerId, entry.SourceKey }).IsUnique();
            entity.HasIndex(entry => new { entry.LedgerId, entry.OccurredAt });
            entity.HasIndex(entry => entry.PlanId);
        });
    }

    /// <summary>AIC scale is two decimal places. The precision leaves room for a tenant balance.</summary>
    private const int AiCreditAmountPrecision = 18;

    private const int AiCreditAmountScale = 2;
}
