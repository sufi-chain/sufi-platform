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
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCMS.MongoDB;

public static class CMSMongoDbContextExtensions
{
    public static void ConfigureSufiCMS(this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        // Culture variants are embedded in the content document.
        builder.Entity<Page>(b => b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "Contents");
        builder.Entity<PageRevision>(b => b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "PageRevisions");
        builder.Entity<CmsPreviewShareToken>(b => b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "PreviewShareTokens");
        builder.Entity<SiteSettings>(b => b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "SiteSettings");
        builder.Entity<CmsPendingAction>(b => b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "PendingActions");
        builder.Entity<CmsMediaUsage>(b => b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "MediaUsages");
        builder.Entity<CmsWebhookSubscription>(b => b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "WebhookSubscriptions");
        builder.Entity<CmsWebhookDelivery>(b => b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "WebhookDeliveries");
        builder.Entity<RedirectRule>(b => b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "RedirectRules");
        builder.Entity<RobotsTxt>(b => b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "RobotsTxt");
        builder.Entity<AnalyticsEvent>(b => b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "AnalyticsEvents");
        builder.Entity<CommentThread>(b => b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "CommentThreads");
        builder.Entity<Comment>(b => b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "Comments");
        builder.Entity<Reaction>(b => b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "Reactions");
        builder.Entity<Rating>(b => b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "Ratings");
        builder.Entity<CmsCustomDomain>(b => b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "CustomDomains");
    }
}
