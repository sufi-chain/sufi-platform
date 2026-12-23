using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCMS.Analytics;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using SufiChain.SufiPlatform.SufiCMS.Engagement;
using SufiChain.SufiPlatform.SufiCMS.Media;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.PendingActions;
using SufiChain.SufiPlatform.SufiCMS.Seo;
using SufiChain.SufiPlatform.SufiCMS.Site;
using SufiChain.SufiPlatform.SufiCMS.Webhooks;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace SufiChain.SufiPlatform.SufiCMS.EntityFrameworkCore;

public static class CMSDbContextModelCreatingExtensions
{
    public static void ConfigureSufiCMS(this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<Page>(b =>
        {
            b.ToTable(SufiCMSDbProperties.DbTablePrefix + "Contents", SufiCMSDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Slug).IsRequired().HasMaxLength(CMSConsts.MaxSlugLength);
            b.Property(x => x.ShowBreadcrumb).HasDefaultValue(false);
            b.Property(x => x.DefaultCulture).IsRequired().HasMaxLength(CMSConsts.MaxCultureLength);
            b.HasIndex(x => new { x.TenantId, x.Kind, x.Slug })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");
            b.HasIndex(x => new { x.TenantId, x.Kind, x.Status });
            b.HasIndex(x => new { x.TenantId, x.LastModificationTime });
            // Title search is a Contains on the variant and will not seek an index.
            b.HasIndex(x => new { x.Status, x.ScheduledAt });
            b.HasMany(x => x.Variants).WithOne().HasForeignKey(x => x.PageId).IsRequired().OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PageVariant>(b =>
        {
            b.ToTable(SufiCMSDbProperties.DbTablePrefix + "ContentVariants", SufiCMSDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Culture).IsRequired().HasMaxLength(CMSConsts.MaxCultureLength);
            b.Property(x => x.Title).IsRequired().HasMaxLength(CMSConsts.MaxTitleLength);
            b.Property(x => x.Excerpt).HasMaxLength(CMSConsts.MaxExcerptLength);
            b.Property(x => x.PublishedExcerpt).HasMaxLength(CMSConsts.MaxExcerptLength);
            b.Property(x => x.DraftHtml).IsRequired();
            b.Property(x => x.PublishedHash).HasMaxLength(CMSConsts.MaxHashLength);
            b.Property(x => x.PublishedTitle).HasMaxLength(CMSConsts.MaxTitleLength);
            b.Property(x => x.MetaTitle).HasMaxLength(CMSConsts.MaxTitleLength);
            b.Property(x => x.PublishedMetaTitle).HasMaxLength(CMSConsts.MaxTitleLength);
            b.Property(x => x.MetaDescription).HasMaxLength(CMSConsts.MaxMetaDescriptionLength);
            b.Property(x => x.PublishedMetaDescription).HasMaxLength(CMSConsts.MaxMetaDescriptionLength);
            b.Property(x => x.CanonicalUrl).HasMaxLength(CMSConsts.MaxUrlLength);
            b.Property(x => x.PublishedCanonicalUrl).HasMaxLength(CMSConsts.MaxUrlLength);
            b.Property(x => x.ReviewNote).HasMaxLength(CMSConsts.MaxReviewNoteLength);
            b.Property(x => x.SourceCulture).HasMaxLength(CMSConsts.MaxCultureLength);
            b.Property(x => x.SourceHashAtTranslation).HasMaxLength(CMSConsts.MaxHashLength);
            b.HasIndex(x => new { x.PageId, x.Culture }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.ReviewStatus });
        });

        builder.Entity<PageRevision>(b =>
        {
            b.ToTable(SufiCMSDbProperties.DbTablePrefix + "PageRevisions", SufiCMSDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Culture).IsRequired().HasMaxLength(CMSConsts.MaxCultureLength);
            b.Property(x => x.Html).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.PageId, x.Culture, x.LastSavedAt });
            b.HasIndex(x => new { x.TenantId, x.Source, x.CreationTime });
        });

        builder.Entity<CmsPreviewShareToken>(b =>
        {
            b.ToTable(SufiCMSDbProperties.DbTablePrefix + "PreviewShareTokens", SufiCMSDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Culture).IsRequired().HasMaxLength(CMSConsts.MaxCultureLength);
            b.Property(x => x.TokenHash).IsRequired().HasMaxLength(CMSConsts.MaxHashLength);
            b.HasIndex(x => x.TokenHash).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.PageId });
        });

        builder.Entity<SiteSettings>(b =>
        {
            b.ToTable(SufiCMSDbProperties.DbTablePrefix + "SiteSettings", SufiCMSDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.PublishedHash).HasMaxLength(CMSConsts.MaxHashLength);
            b.Property(x => x.ExternalStylesheetUrls).HasMaxLength(CMSConsts.MaxListLength);
            b.Property(x => x.ExternalScriptUrls).HasMaxLength(CMSConsts.MaxListLength);
            b.Property(x => x.DesignTokens).IsRequired().HasMaxLength(CMSConsts.MaxDesignTokensLength);
            b.Property(x => x.DesignNotes).HasMaxLength(CMSConsts.MaxDesignNotesLength);
            b.Property(x => x.DefaultCulture).IsRequired().HasMaxLength(CMSConsts.MaxCultureLength);
            b.Property(x => x.EnabledCultures).IsRequired().HasMaxLength(CMSConsts.MaxListLength);
            b.Property(x => x.DeliveryCorsOrigins).HasMaxLength(CMSConsts.MaxListLength);
            b.Property(x => x.PublicHosts).HasMaxLength(CMSConsts.MaxListLength);
            b.HasIndex(x => x.TenantId).IsUnique().HasFilter("[IsDeleted] = 0");
        });

        builder.Entity<CmsPendingAction>(b =>
        {
            b.ToTable(SufiCMSDbProperties.DbTablePrefix + "PendingActions", SufiCMSDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Culture).HasMaxLength(CMSConsts.MaxCultureLength);
            b.Property(x => x.Summary).IsRequired().HasMaxLength(CMSConsts.MaxDescriptionLength);
            b.Property(x => x.PayloadJson).IsRequired().HasMaxLength(CMSConsts.MaxPayloadJsonLength);
            b.Property(x => x.ResultJson).HasMaxLength(CMSConsts.MaxPayloadJsonLength);
            b.Property(x => x.Error).HasMaxLength(CMSConsts.MaxDescriptionLength);
            b.HasIndex(x => new { x.TenantId, x.RequestedByUserId, x.Status });
            b.HasIndex(x => new { x.TenantId, x.Kind, x.Status, x.ResolvedAt });
        });

        builder.Entity<CmsMediaUsage>(b =>
        {
            b.ToTable(SufiCMSDbProperties.DbTablePrefix + "MediaUsages", SufiCMSDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Culture).IsRequired().HasMaxLength(CMSConsts.MaxCultureLength);
            b.HasIndex(x => new { x.TenantId, x.PageId, x.Culture, x.FileId, x.Kind }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.FileId });
        });

        builder.Entity<CmsWebhookSubscription>(b =>
        {
            b.ToTable(SufiCMSDbProperties.DbTablePrefix + "WebhookSubscriptions", SufiCMSDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Name).IsRequired().HasMaxLength(CMSConsts.MaxNameLength);
            b.Property(x => x.Url).IsRequired().HasMaxLength(CMSConsts.MaxUrlLength);
            b.Property(x => x.Events).IsRequired().HasMaxLength(CMSConsts.MaxWebhookEventsLength);
            b.Property(x => x.SecretEncrypted).IsRequired().HasMaxLength(CMSConsts.MaxWebhookSecretLength);
            b.Property(x => x.LastStatus).HasMaxLength(CMSConsts.MaxWebhookStatusLength);
            b.HasIndex(x => new { x.TenantId, x.IsActive });
        });

        builder.Entity<CmsWebhookDelivery>(b =>
        {
            b.ToTable(SufiCMSDbProperties.DbTablePrefix + "WebhookDeliveries", SufiCMSDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Event).IsRequired().HasMaxLength(CMSConsts.MaxKeyLength);
            b.Property(x => x.Error).HasMaxLength(CMSConsts.MaxWebhookStatusLength);
            b.HasIndex(x => new { x.TenantId, x.SubscriptionId, x.CreationTime });
        });

        builder.Entity<RedirectRule>(b =>
        {
            b.ToTable(SufiCMSDbProperties.DbTablePrefix + "RedirectRules", SufiCMSDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.FromPath).IsRequired().HasMaxLength(CMSConsts.MaxRouteLength);
            b.Property(x => x.ToPath).IsRequired().HasMaxLength(CMSConsts.MaxRouteLength);
            b.HasIndex(x => new { x.TenantId, x.FromPath }).IsUnique().HasFilter("[IsDeleted] = 0");
        });

        builder.Entity<RobotsTxt>(b =>
        {
            b.ToTable(SufiCMSDbProperties.DbTablePrefix + "RobotsTxt", SufiCMSDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Body).IsRequired().HasMaxLength(CMSConsts.MaxRobotsBodyLength);
        });

        builder.Entity<AnalyticsEvent>(b =>
        {
            b.ToTable(SufiCMSDbProperties.DbTablePrefix + "AnalyticsEvents", SufiCMSDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Route).IsRequired().HasMaxLength(CMSConsts.MaxRouteLength);
            b.Property(x => x.TrackKey).HasMaxLength(CMSConsts.MaxAnalyticsTrackKeyLength);
            b.Property(x => x.Culture).HasMaxLength(CMSConsts.MaxCultureLength);
            b.Property(x => x.Referrer).HasMaxLength(CMSConsts.MaxAnalyticsReferrerLength);
            b.Property(x => x.SessionKey).HasMaxLength(CMSConsts.MaxAnalyticsSessionKeyLength);
            b.HasIndex(x => new { x.TenantId, x.Route, x.OccurredAt });
            b.HasIndex(x => new { x.TenantId, x.PageId, x.OccurredAt });
        });

        builder.Entity<CommentThread>(b =>
        {
            b.ToTable(SufiCMSDbProperties.DbTablePrefix + "CommentThreads", SufiCMSDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.TargetType).IsRequired().HasMaxLength(CMSConsts.MaxNameLength);
            b.HasIndex(x => new { x.TenantId, x.TargetType, x.TargetId }).IsUnique().HasFilter("[IsDeleted] = 0");
        });

        builder.Entity<Comment>(b =>
        {
            b.ToTable(SufiCMSDbProperties.DbTablePrefix + "Comments", SufiCMSDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.AuthorName).HasMaxLength(CMSConsts.MaxDisplayNameLength);
            b.Property(x => x.Body).IsRequired().HasMaxLength(CMSConsts.MaxCommentBodyLength);
            b.HasIndex(x => new { x.TenantId, x.Status });
            b.HasIndex(x => x.CommentThreadId);
        });

        builder.Entity<Reaction>(b =>
        {
            b.ToTable(SufiCMSDbProperties.DbTablePrefix + "Reactions", SufiCMSDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Kind).IsRequired().HasMaxLength(CMSConsts.MaxKeyLength);
            b.HasIndex(x => new { x.TenantId, x.PageId, x.Kind }).IsUnique().HasFilter("[IsDeleted] = 0");
        });

        builder.Entity<Rating>(b =>
        {
            b.ToTable(SufiCMSDbProperties.DbTablePrefix + "Ratings", SufiCMSDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.SessionKey).HasMaxLength(CMSConsts.MaxAnalyticsSessionKeyLength);
            b.HasIndex(x => new { x.TenantId, x.PageId, x.UserId, x.SessionKey }).IsUnique().HasFilter("[IsDeleted] = 0");
        });

        builder.Entity<CmsCustomDomain>(b =>
        {
            b.ToTable(SufiCMSDbProperties.DbTablePrefix + "CustomDomains", SufiCMSDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Host).IsRequired().HasMaxLength(CMSConsts.MaxHostLength);
            b.Property(x => x.VerificationToken).IsRequired().HasMaxLength(CMSConsts.MaxHashLength);
            b.HasIndex(x => x.Host)
                .IsUnique()
                .HasFilter("[IsDeleted] = 0 AND [Status] = " + (int)CmsCustomDomainStatus.Verified);
            b.HasIndex(x => new { x.TenantId, x.Status });
        });
    }
}
