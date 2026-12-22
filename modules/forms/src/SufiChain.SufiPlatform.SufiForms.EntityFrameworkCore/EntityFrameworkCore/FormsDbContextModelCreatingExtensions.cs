using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Jobs;
using SufiChain.SufiPlatform.SufiForms.Records;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace SufiChain.SufiPlatform.SufiForms.EntityFrameworkCore;

public static class FormsDbContextModelCreatingExtensions
{
    public static void ConfigureSufiForms(this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        // FormField is Entity<Guid> (DDD child of FormDefinition). Use HasMany + cascade —
        // OwnsMany conflicts because EF/ABP already register Entity<> types as non-owned.
        builder.Entity<FormField>(b =>
        {
            b.ToTable(SufiFormsDbProperties.DbTablePrefix + "FormFields", SufiFormsDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(f => f.Name).IsRequired().HasMaxLength(SufiFormsConsts.MaxKeyLength);
            b.Property(f => f.DisplayName).IsRequired().HasMaxLength(SufiFormsConsts.MaxDisplayNameLength);
            b.Property(f => f.DisplayNameKey).HasMaxLength(SufiFormsConsts.MaxKeyLength);
            b.Property(f => f.OptionsJson).HasMaxLength(SufiFormsConsts.MaxFieldOptionsJsonLength);
            b.Property<Guid>("FormDefinitionId");
            b.HasIndex("FormDefinitionId", nameof(FormField.DisplayOrder));
            b.HasIndex("FormDefinitionId", nameof(FormField.Name));
            b.HasMany(f => f.BranchRules)
                .WithOne()
                .HasForeignKey(rule => rule.FieldId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
            b.Navigation(f => f.BranchRules).AutoInclude();
        });

        builder.Entity<FormFieldBranchRule>(b =>
        {
            b.ToTable(SufiFormsDbProperties.DbTablePrefix + "FormFieldBranchRules", SufiFormsDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureMultiTenant();
            b.Property(x => x.ConditionKind).IsRequired();
            b.Property(x => x.Action).IsRequired();
            b.Property(x => x.ConditionFieldKey).HasMaxLength(SufiFormsConsts.MaxConditionFieldLength);
            b.Property(x => x.ConditionValue).HasMaxLength(SufiFormsConsts.MaxConditionValueLength);
            b.Property(x => x.TargetKey).HasMaxLength(SufiFormsConsts.MaxBranchTargetLength);
            b.HasIndex(x => new { x.TenantId, x.FieldId, x.SortOrder });
        });

        builder.Entity<FormPageBranchRule>(b =>
        {
            b.ToTable(SufiFormsDbProperties.DbTablePrefix + "FormPageBranchRules", SufiFormsDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureMultiTenant();
            b.Property(x => x.ConditionKind).IsRequired();
            b.Property(x => x.Action).IsRequired();
            b.Property(x => x.ConditionFieldKey).HasMaxLength(SufiFormsConsts.MaxConditionFieldLength);
            b.Property(x => x.ConditionValue).HasMaxLength(SufiFormsConsts.MaxConditionValueLength);
            b.Property(x => x.TargetKey).HasMaxLength(SufiFormsConsts.MaxBranchTargetLength);
            b.HasIndex(x => new { x.TenantId, x.PageId, x.SortOrder });
        });

        builder.Entity<FormPage>(b =>
        {
            b.ToTable(SufiFormsDbProperties.DbTablePrefix + "FormPages", SufiFormsDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureMultiTenant();
            b.Property(x => x.Key).IsRequired().HasMaxLength(SufiFormsConsts.MaxKeyLength);
            b.Property(x => x.DisplayName).IsRequired().HasMaxLength(SufiFormsConsts.MaxDisplayNameLength);
            b.HasIndex(x => new { x.FormDefinitionId, x.Key }).IsUnique();
            b.HasIndex(x => new { x.FormDefinitionId, x.DisplayOrder });
            b.HasMany(x => x.BranchRules)
                .WithOne()
                .HasForeignKey(rule => rule.PageId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
            b.Navigation(x => x.BranchRules).AutoInclude();
        });

        builder.Entity<FormDefinition>(b =>
        {
            b.ToTable(SufiFormsDbProperties.DbTablePrefix + "FormDefinitions", SufiFormsDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Key).IsRequired().HasMaxLength(SufiFormsConsts.MaxKeyLength);
            b.Property(x => x.Name).IsRequired().HasMaxLength(SufiFormsConsts.MaxNameLength);
            b.Property(x => x.DisplayName).IsRequired().HasMaxLength(SufiFormsConsts.MaxDisplayNameLength);
            b.Property(x => x.Description).HasMaxLength(SufiFormsConsts.MaxDescriptionLength);
            b.Property(x => x.TagScope).IsRequired().HasMaxLength(SufiFormsConsts.MaxTagScopeLength);
            b.Property(x => x.AllowAnonymousPublic).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.Key })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");
            b.HasIndex(x => new { x.TenantId, x.PublishState, x.IsActive });

            b.HasMany(x => x.Fields)
                .WithOne()
                .HasForeignKey("FormDefinitionId")
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
            b.Navigation(x => x.Fields).AutoInclude();
            b.HasMany(x => x.Pages)
                .WithOne()
                .HasForeignKey(x => x.FormDefinitionId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
            b.Navigation(x => x.Pages).AutoInclude();
        });

        builder.Entity<FormRecord>(b =>
        {
            b.ToTable(SufiFormsDbProperties.DbTablePrefix + "FormRecords", SufiFormsDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.FormKey).IsRequired().HasMaxLength(SufiFormsConsts.MaxKeyLength);
            b.Property(x => x.ValuesJson).IsRequired().HasMaxLength(SufiFormsConsts.MaxValuesJsonLength);
            b.Property(x => x.SourceModule).HasMaxLength(SufiFormsConsts.MaxSourceModuleLength);
            b.Property(x => x.ExternalReference).HasMaxLength(SufiFormsConsts.MaxExternalReferenceLength);
            b.HasIndex(x => new { x.TenantId, x.FormKey, x.CreationTime });
            b.HasIndex(x => new { x.TenantId, x.FormKey, x.ExternalReference });
            b.HasIndex(x => new { x.TenantId, x.WorkflowInstanceId });
            b.HasIndex(x => new { x.TenantId, x.ChatSessionId });
        });

        builder.Entity<FormRecordIndex>(b =>
        {
            b.ToTable(SufiFormsDbProperties.DbTablePrefix + "FormRecordIndexes", SufiFormsDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.FormKey).IsRequired().HasMaxLength(SufiFormsConsts.MaxKeyLength);
            b.Property(x => x.FieldName).IsRequired().HasMaxLength(SufiFormsConsts.MaxKeyLength);
            b.Property(x => x.TextValue).HasMaxLength(512);

            // Projection query indexes — the main performance-critical indexes for Query DSL
            b.HasIndex(x => new { x.TenantId, x.FormKey, x.FieldName, x.TextValue });
            b.HasIndex(x => new { x.TenantId, x.FormKey, x.FieldName, x.NumericValue });
            b.HasIndex(x => new { x.TenantId, x.FormKey, x.FieldName, x.DateTimeValue });
            b.HasIndex(x => new { x.TenantId, x.FormKey, x.FieldName, x.GuidValue });
            b.HasIndex(x => x.FormRecordId);
        });

        builder.Entity<FormDataJob>(b =>
        {
            b.ToTable(SufiFormsDbProperties.DbTablePrefix + "FormDataJobs", SufiFormsDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.FormKey).IsRequired().HasMaxLength(SufiFormsConsts.MaxKeyLength);
            b.Property(x => x.FilterSnapshot).HasMaxLength(SufiFormsConsts.MaxFilterSnapshotLength);
            b.Property(x => x.ErrorSummary).HasMaxLength(SufiFormsConsts.MaxErrorSummaryLength);
            b.HasIndex(x => new { x.TenantId, x.FormDefinitionId, x.Status });
            b.HasIndex(x => new { x.TenantId, x.RequestedByUserId, x.CreationTime });
        });
    }
}
