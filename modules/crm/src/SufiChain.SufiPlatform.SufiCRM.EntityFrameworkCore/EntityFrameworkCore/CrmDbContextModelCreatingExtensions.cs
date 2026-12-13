using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCRM.Activities;
using SufiChain.SufiPlatform.SufiCRM.Companies;
using SufiChain.SufiPlatform.SufiCRM.Deals;
using SufiChain.SufiPlatform.SufiCRM.Pipelines;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace SufiChain.SufiPlatform.SufiCRM.EntityFrameworkCore;

public static class CrmDbContextModelCreatingExtensions
{
    public static void ConfigureCrmDeals(this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<Company>(b =>
        {
            b.ToTable(SufiCRMDbProperties.DbTablePrefix + "Companies", SufiCRMDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Name).IsRequired().HasMaxLength(CrmDealConsts.MaxCompanyNameLength);
            b.Property(x => x.Website).HasMaxLength(CrmDealConsts.MaxWebsiteLength);
            b.Property(x => x.Email).HasMaxLength(CrmDealConsts.MaxEmailLength);
            b.Property(x => x.PhoneNumber).HasMaxLength(CrmDealConsts.MaxPhoneNumberLength);
            b.HasIndex(x => new { x.TenantId, x.Name });
        });

        builder.Entity<ContactCompanyLink>(b =>
        {
            b.ToTable(SufiCRMDbProperties.DbTablePrefix + "ContactCompanyLinks", SufiCRMDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.JobTitle).HasMaxLength(CrmDealConsts.MaxJobTitleLength);
            b.HasIndex(x => new { x.TenantId, x.ContactId, x.CompanyId }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.CompanyId });
        });

        builder.Entity<Pipeline>(b =>
        {
            b.ToTable(SufiCRMDbProperties.DbTablePrefix + "Pipelines", SufiCRMDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Name).IsRequired().HasMaxLength(CrmDealConsts.MaxPipelineNameLength);
            b.HasIndex(x => new { x.TenantId, x.IsDefault });
        });

        builder.Entity<Stage>(b =>
        {
            b.ToTable(SufiCRMDbProperties.DbTablePrefix + "Stages", SufiCRMDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Name).IsRequired().HasMaxLength(CrmDealConsts.MaxStageNameLength);
            b.HasIndex(x => new { x.TenantId, x.PipelineId, x.SortOrder });
        });

        builder.Entity<Deal>(b =>
        {
            b.ToTable(SufiCRMDbProperties.DbTablePrefix + "Deals", SufiCRMDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Title).IsRequired().HasMaxLength(CrmDealConsts.MaxDealTitleLength);
            b.Property(x => x.Currency).HasMaxLength(CrmDealConsts.MaxCurrencyLength);
            b.Property(x => x.Amount).HasPrecision(18, 2);
            b.HasIndex(x => new { x.TenantId, x.PipelineId, x.StageId });
            b.HasIndex(x => new { x.TenantId, x.CompanyId });
        });

        builder.Entity<Activity>(b =>
        {
            b.ToTable(SufiCRMDbProperties.DbTablePrefix + "Activities", SufiCRMDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Subject).IsRequired().HasMaxLength(CrmDealConsts.MaxActivitySubjectLength);
            b.Property(x => x.Body).HasMaxLength(CrmDealConsts.MaxActivityBodyLength);
            b.HasIndex(x => new { x.TenantId, x.DealId, x.OccurredAt });
            b.HasIndex(x => new { x.TenantId, x.CompanyId, x.OccurredAt });
        });
    }
}
