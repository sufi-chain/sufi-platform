using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiFinance.Accounting;
using SufiChain.SufiPlatform.SufiFinance.Currencies;
using SufiChain.SufiPlatform.SufiFinance.EntityFrameworkCore.Eventing;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace SufiChain.SufiPlatform.SufiFinance.EntityFrameworkCore;

public static class SufiFinanceDbContextModelCreatingExtensions
{
    public static void ConfigureSufiFinance(this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<Currency>(entity =>
        {
            entity.ToTable(SufiFinanceDbProperties.DbTablePrefix + "Currencies", SufiFinanceDbProperties.DbSchema);
            entity.ConfigureByConvention();

            entity.Property(currency => currency.Code)
                .IsRequired()
                .HasMaxLength(SufiFinanceConsts.CurrencyCodeLength);
            entity.Property(currency => currency.Name)
                .IsRequired()
                .HasMaxLength(SufiFinanceConsts.CurrencyNameLength);
            entity.Property(currency => currency.Symbol)
                .IsRequired()
                .HasMaxLength(SufiFinanceConsts.CurrencySymbolLength);
            entity.Property(currency => currency.BaseUnitCode)
                .HasMaxLength(SufiFinanceConsts.CurrencyCodeLength);
            entity.Property(currency => currency.BaseUnitRatio)
                .HasPrecision(28, 12);

            entity.HasIndex(currency => new { currency.TenantId, currency.Code })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");
            entity.HasIndex(currency => new { currency.TenantId, currency.IsActive });
            entity.HasIndex(currency => currency.BaseUnitCode);
        });

        builder.Entity<ChartOfAccounts>(entity =>
        {
            entity.ToTable(SufiFinanceDbProperties.DbTablePrefix + "ChartsOfAccounts", SufiFinanceDbProperties.DbSchema);
            entity.ConfigureByConvention();
            entity.Property(item => item.Name)
                .IsRequired()
                .HasMaxLength(SufiFinanceAccountingConsts.AccountNameLength);
            entity.Property(item => item.BaseCurrencyCode)
                .IsRequired()
                .HasMaxLength(SufiFinanceConsts.CurrencyCodeLength);
            entity.HasIndex(item => new { item.TenantId, item.Name });
            entity.HasMany(item => item.Accounts)
                .WithOne()
                .HasForeignKey(item => item.ChartOfAccountsId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.Navigation(item => item.Accounts).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        builder.Entity<Account>(entity =>
        {
            entity.ToTable(SufiFinanceDbProperties.DbTablePrefix + "Accounts", SufiFinanceDbProperties.DbSchema);
            entity.ConfigureByConvention();
            entity.Property(item => item.Code)
                .IsRequired()
                .HasMaxLength(SufiFinanceAccountingConsts.AccountCodeLength);
            entity.Property(item => item.Name)
                .IsRequired()
                .HasMaxLength(SufiFinanceAccountingConsts.AccountNameLength);
            entity.Property(item => item.Type).HasConversion<int>();
            entity.Property(item => item.Status).HasConversion<int>();
            entity.HasIndex(item => new { item.ChartOfAccountsId, item.Code }).IsUnique();
            entity.HasIndex(item => new { item.ChartOfAccountsId, item.ParentId });
            entity.HasOne<Account>()
                .WithMany()
                .HasForeignKey(item => item.ParentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Dimension>(entity =>
        {
            entity.ToTable(SufiFinanceDbProperties.DbTablePrefix + "Dimensions", SufiFinanceDbProperties.DbSchema);
            entity.ConfigureByConvention();
            entity.Property(item => item.Code)
                .IsRequired()
                .HasMaxLength(SufiFinanceAccountingConsts.DimensionCodeLength);
            entity.Property(item => item.Name)
                .IsRequired()
                .HasMaxLength(SufiFinanceAccountingConsts.DimensionNameLength);
            entity.Property(item => item.Status).HasConversion<int>();
            entity.HasIndex(item => new { item.TenantId, item.Code })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");
            entity.HasMany(item => item.Values)
                .WithOne()
                .HasForeignKey(item => item.DimensionId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.Navigation(item => item.Values).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        builder.Entity<DimensionValue>(entity =>
        {
            entity.ToTable(SufiFinanceDbProperties.DbTablePrefix + "DimensionValues", SufiFinanceDbProperties.DbSchema);
            entity.ConfigureByConvention();
            entity.Property(item => item.Code)
                .IsRequired()
                .HasMaxLength(SufiFinanceAccountingConsts.DimensionValueCodeLength);
            entity.Property(item => item.Name)
                .IsRequired()
                .HasMaxLength(SufiFinanceAccountingConsts.DimensionValueNameLength);
            entity.Property(item => item.Status).HasConversion<int>();
            entity.HasIndex(item => new { item.DimensionId, item.Code }).IsUnique();
        });

        builder.Entity<FiscalYear>(entity =>
        {
            entity.ToTable(SufiFinanceDbProperties.DbTablePrefix + "FiscalYears", SufiFinanceDbProperties.DbSchema);
            entity.ConfigureByConvention();
            entity.Property(item => item.Name)
                .IsRequired()
                .HasMaxLength(SufiFinanceAccountingConsts.AccountNameLength);
            entity.HasIndex(item => new { item.TenantId, item.StartDate, item.EndDate });
            entity.HasMany(item => item.Periods)
                .WithOne()
                .HasForeignKey(item => item.FiscalYearId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.Navigation(item => item.Periods).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        builder.Entity<FiscalPeriod>(entity =>
        {
            entity.ToTable(SufiFinanceDbProperties.DbTablePrefix + "FiscalPeriods", SufiFinanceDbProperties.DbSchema);
            entity.ConfigureByConvention();
            entity.Property(item => item.Name)
                .IsRequired()
                .HasMaxLength(SufiFinanceAccountingConsts.AccountNameLength);
            entity.Property(item => item.Status).HasConversion<int>();
            entity.HasIndex(item => new { item.FiscalYearId, item.StartDate, item.EndDate }).IsUnique();
        });

        builder.Entity<Journal>(entity =>
        {
            entity.ToTable(SufiFinanceDbProperties.DbTablePrefix + "Journals", SufiFinanceDbProperties.DbSchema);
            entity.ConfigureByConvention();
            entity.Property(item => item.Code)
                .IsRequired()
                .HasMaxLength(SufiFinanceAccountingConsts.AccountCodeLength);
            entity.Property(item => item.Name)
                .IsRequired()
                .HasMaxLength(SufiFinanceAccountingConsts.AccountNameLength);
            entity.HasIndex(item => new { item.TenantId, item.Code })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");
        });

        builder.Entity<JournalEntry>(entity =>
        {
            entity.ToTable(SufiFinanceDbProperties.DbTablePrefix + "JournalEntries", SufiFinanceDbProperties.DbSchema);
            entity.ConfigureByConvention();
            entity.Property(item => item.EntryNumber)
                .IsRequired()
                .HasMaxLength(SufiFinanceAccountingConsts.JournalEntryNumberLength);
            entity.Property(item => item.CurrencyCode)
                .IsRequired()
                .HasMaxLength(SufiFinanceConsts.CurrencyCodeLength);
            entity.Property(item => item.BaseCurrencyCode)
                .IsRequired()
                .HasMaxLength(SufiFinanceConsts.CurrencyCodeLength);
            entity.Property(item => item.Description)
                .HasMaxLength(SufiFinanceAccountingConsts.JournalLineDescriptionLength);
            entity.Property(item => item.Status).HasConversion<int>();
            entity.OwnsOne(item => item.SourceReference, source =>
            {
                source.Property(item => item.SourceType)
                    .IsRequired()
                    .HasMaxLength(SufiFinanceAccountingConsts.SourceTypeLength)
                    .HasColumnName("SourceType");
                source.Property(item => item.SourceId)
                    .IsRequired()
                    .HasMaxLength(SufiFinanceAccountingConsts.SourceIdLength)
                    .HasColumnName("SourceId");
                source.Property(item => item.SourceEventId)
                    .HasColumnName("SourceEventId");
            });
            entity.HasIndex(item => new { item.TenantId, item.EntryNumber })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");
            entity.HasIndex(item => new { item.TenantId, item.FiscalPeriodId, item.Status });
            entity.HasMany(item => item.Lines)
                .WithOne()
                .HasForeignKey(item => item.JournalEntryId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.Navigation(item => item.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        builder.Entity<JournalLine>(entity =>
        {
            entity.ToTable(SufiFinanceDbProperties.DbTablePrefix + "JournalLines", SufiFinanceDbProperties.DbSchema);
            entity.ConfigureByConvention();
            entity.Property(item => item.CurrencyCode)
                .IsRequired()
                .HasMaxLength(SufiFinanceConsts.CurrencyCodeLength);
            entity.Property(item => item.BaseCurrencyCode)
                .IsRequired()
                .HasMaxLength(SufiFinanceConsts.CurrencyCodeLength);
            entity.Property(item => item.Description)
                .HasMaxLength(SufiFinanceAccountingConsts.JournalLineDescriptionLength);
            entity.Property(item => item.DebitAmount).HasPrecision(28, 12);
            entity.Property(item => item.CreditAmount).HasPrecision(28, 12);
            entity.Property(item => item.BaseDebitAmount).HasPrecision(28, 12);
            entity.Property(item => item.BaseCreditAmount).HasPrecision(28, 12);
            entity.Property(item => item.ExchangeRate).HasPrecision(28, 12);
            entity.HasIndex(item => new { item.JournalEntryId, item.AccountId });
            entity.OwnsMany(item => item.Dimensions, dimensions =>
            {
                dimensions.ToTable(SufiFinanceDbProperties.DbTablePrefix + "JournalLineDimensions", SufiFinanceDbProperties.DbSchema);
                dimensions.WithOwner().HasForeignKey("JournalLineId");
                dimensions.Property(item => item.DimensionId).IsRequired();
                dimensions.Property(item => item.ValueId).IsRequired();
                dimensions.HasKey("JournalLineId", "DimensionId");
                dimensions.HasIndex(item => item.ValueId);
            });
            entity.Navigation(item => item.Dimensions).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        builder.Entity<PostingRule>(entity =>
        {
            entity.ToTable(SufiFinanceDbProperties.DbTablePrefix + "PostingRules", SufiFinanceDbProperties.DbSchema);
            entity.ConfigureByConvention();
            entity.Property(item => item.RuleKey)
                .IsRequired()
                .HasMaxLength(SufiFinanceAccountingConsts.PostingRuleKeyLength);
            entity.Property(item => item.SourceType)
                .IsRequired()
                .HasMaxLength(SufiFinanceAccountingConsts.SourceTypeLength);
            entity.Property(item => item.Name)
                .IsRequired()
                .HasMaxLength(SufiFinanceAccountingConsts.PostingRuleNameLength);
            entity.HasIndex(item => new { item.TenantId, item.RuleKey })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");
            entity.HasIndex(item => new { item.TenantId, item.SourceType, item.IsActive });
            entity.OwnsMany(item => item.Lines, lines =>
            {
                lines.ToTable(SufiFinanceDbProperties.DbTablePrefix + "PostingRuleLines", SufiFinanceDbProperties.DbSchema);
                lines.WithOwner().HasForeignKey("PostingRuleId");
                lines.Property(item => item.AccountId).IsRequired();
                lines.Property(item => item.Side).HasConversion<int>();
                lines.Property(item => item.AmountMultiplier).HasPrecision(18, 8);
                lines.HasKey("PostingRuleId", "AccountId");
                lines.HasIndex(item => item.AccountId);
            });
            entity.Navigation(item => item.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        builder.Entity<EventInboxReceiptRecord>(entity =>
        {
            entity.ToTable(
                SufiFinanceDbProperties.DbTablePrefix + "EventInboxReceipts",
                SufiFinanceDbProperties.DbSchema);
            entity.ConfigureByConvention();
            entity.Property(item => item.Consumer)
                .IsRequired()
                .HasMaxLength(256);
            entity.Property(item => item.Status).HasConversion<int>();
            entity.Property(item => item.LastError).HasMaxLength(4000);
            entity.Property(item => item.CorrelationId).HasMaxLength(256);
            entity.Property(item => item.CausationId).HasMaxLength(256);
            entity.Property(item => item.ConcurrencyStamp)
                .IsRequired()
                .HasMaxLength(40)
                .IsConcurrencyToken();
            entity.HasIndex(item => new { item.TenantId, item.Consumer, item.EventId })
                .IsUnique();
            entity.HasIndex(item => new { item.Status, item.NextAttemptAt });
            entity.HasIndex(item => new { item.TenantId, item.Consumer, item.LastFailedAt });
        });
    }

}
