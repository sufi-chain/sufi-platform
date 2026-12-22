using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace SufiChain.SufiPlatform.HelpDesk.EntityFrameworkCore;

public static class HelpDeskDbContextModelCreatingExtensions
{
    public static void ConfigureHelpDesk(this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<HelpDeskProject>(b =>
        {
            b.ToTable(SufiHelpDeskDbProperties.DbTablePrefix + "Projects", SufiHelpDeskDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Name).IsRequired().HasMaxLength(HelpDeskConsts.MaxProjectNameLength);
            b.Property(x => x.Slug).IsRequired().HasMaxLength(HelpDeskConsts.MaxProjectSlugLength);
            b.Property(x => x.Key).HasMaxLength(HelpDeskConsts.MaxProjectKeyLength);
            b.Property(x => x.IsKnowledgeBasePublic).IsRequired();
            b.Property(x => x.DefaultLanguage).IsRequired().HasMaxLength(HelpDeskConsts.MaxLanguageCodeLength);
            b.Property(x => x.LanguagesJson).HasMaxLength(HelpDeskConsts.MaxLanguagesJsonLength);

            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => new { x.TenantId, x.Slug })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");
            b.HasIndex(x => new { x.TenantId, x.Key })
                .IsUnique()
                .HasFilter("[Key] IS NOT NULL AND [IsDeleted] = 0");
            b.HasIndex(x => x.IsActive);
            b.HasIndex(x => new { x.TenantId, x.Name });
        });

        builder.Entity<ProjectAiWorkspaceAssignment>(b =>
        {
            b.ToTable(SufiHelpDeskDbProperties.DbTablePrefix + "Project.AiWorkspaceAssignments", SufiHelpDeskDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.HooshvareName).IsRequired().HasMaxLength(HelpDeskConsts.MaxProjectNameLength);
            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => x.ProjectId);
            b.HasIndex(x => new { x.TenantId, x.ProjectId, x.Purpose }).IsUnique();
        });

        builder.Entity<HelpDeskProjectAccessGrant>(b =>
        {
            b.ToTable(SufiHelpDeskDbProperties.DbTablePrefix + "ProjectAccessGrants", SufiHelpDeskDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.PrincipalKind).IsRequired();
            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => x.ProjectId);
            b.HasIndex(x => new { x.TenantId, x.ProjectId, x.PrincipalKind, x.PrincipalId })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");
            b.HasIndex(x => new { x.TenantId, x.PrincipalKind, x.PrincipalId });
        });
    }
}
