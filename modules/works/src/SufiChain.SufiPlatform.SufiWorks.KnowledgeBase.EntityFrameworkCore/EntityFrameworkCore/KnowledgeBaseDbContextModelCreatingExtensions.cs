using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.EntityFrameworkCore;

public static class KnowledgeBaseDbContextModelCreatingExtensions
{
    public static void ConfigureKnowledgeBase(this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<KBArticle>(b =>
        {
            b.ToTable(HelpDeskKnowledgeBaseDbProperties.DbTablePrefix + "Articles", HelpDeskKnowledgeBaseDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => x.ProjectId);
            b.HasIndex(x => x.CategoryId);
            b.HasIndex(x => x.Status);
            b.HasIndex(x => x.Visibility);
            b.HasIndex(x => x.IsIndexed);

            b.HasOne<HelpDeskProject>()
                .WithMany()
                .HasForeignKey(x => x.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasMany(x => x.Translations)
                .WithOne(x => x.Article)
                .HasForeignKey(x => x.ArticleId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasMany(x => x.Versions)
                .WithOne(x => x.Article)
                .HasForeignKey(x => x.ArticleId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasMany(x => x.Attachments)
                .WithOne()
                .HasForeignKey(x => x.ArticleId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<KBArticleTranslation>(b =>
        {
            b.ToTable(HelpDeskKnowledgeBaseDbProperties.DbTablePrefix + "ArticleTranslations", HelpDeskKnowledgeBaseDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.LanguageCode).IsRequired().HasMaxLength(KnowledgeBaseConsts.MaxLanguageCodeLength);
            b.Property(x => x.Title).IsRequired().HasMaxLength(KnowledgeBaseConsts.MaxArticleTitleLength);
            b.Property(x => x.Slug).IsRequired().HasMaxLength(KnowledgeBaseConsts.MaxArticleSlugLength);
            b.Property(x => x.Content).IsRequired();
            b.Property(x => x.DraftTitle).HasMaxLength(KnowledgeBaseConsts.MaxArticleTitleLength);
            b.Property(x => x.DraftSlug).HasMaxLength(KnowledgeBaseConsts.MaxArticleSlugLength);

            b.HasIndex(x => new { x.ArticleId, x.LanguageCode }).IsUnique().HasFilter("[IsDeleted] = 0");
            b.HasIndex(x => new { x.LanguageCode, x.Slug });
        });

        builder.Entity<KBArticleAttachment>(b =>
        {
            b.ToTable(HelpDeskKnowledgeBaseDbProperties.DbTablePrefix + "ArticleAttachments", HelpDeskKnowledgeBaseDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName(nameof(KBArticleAttachment.FileId));
            b.Property(x => x.ArticleId).IsRequired();
            b.Property(x => x.FileName).IsRequired().HasMaxLength(KnowledgeBaseConsts.MaxAttachmentFileNameLength);
            b.Property(x => x.MimeType).IsRequired().HasMaxLength(KnowledgeBaseConsts.MaxAttachmentMimeTypeLength);

            b.HasIndex(x => x.ArticleId);
            b.HasIndex(x => new { x.ArticleId, x.Id }).IsUnique();
        });

        builder.Entity<KBArticleVersion>(b =>
        {
            b.ToTable(HelpDeskKnowledgeBaseDbProperties.DbTablePrefix + "ArticleVersions", HelpDeskKnowledgeBaseDbProperties.DbSchema);
            b.ConfigureByConvention();

            // Match KBArticle's soft-delete filter so versions for deleted articles are excluded too.
            b.HasQueryFilter(x => x.Article != null);

            b.Property(x => x.LanguageCode).IsRequired().HasMaxLength(KnowledgeBaseConsts.MaxLanguageCodeLength);
            b.Property(x => x.Title).IsRequired().HasMaxLength(KnowledgeBaseConsts.MaxArticleTitleLength);
            b.Property(x => x.Content).IsRequired();
            b.Property(x => x.CommitMessage).IsRequired().HasMaxLength(KnowledgeBaseConsts.MaxCommitMessageLength);
            b.Property(x => x.GitCommitHash).HasMaxLength(KnowledgeBaseConsts.MaxGitCommitHashLength);
            b.Property(x => x.AuthorName).HasMaxLength(KnowledgeBaseConsts.MaxAuthorNameLength);
            b.Property(x => x.IsDraft).IsRequired().HasDefaultValue(false);

            b.HasIndex(x => x.ArticleId);
            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => new { x.ArticleId, x.LanguageCode, x.VersionNumber }).IsUnique();
            b.HasIndex(x => x.CreationTime);
        });
    }
}
