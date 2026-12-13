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
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiCMS.EntityFrameworkCore;

[ConnectionStringName(SufiCMSDbProperties.ConnectionStringName)]
public interface ICMSDbContext : IEfCoreDbContext
{
    DbSet<Page> Pages { get; }
    DbSet<PageVariant> PageVariants { get; }
    DbSet<PageRevision> PageRevisions { get; }
    DbSet<CmsPreviewShareToken> CmsPreviewShareTokens { get; }
    DbSet<SiteSettings> SiteSettings { get; }
    DbSet<CmsPendingAction> CmsPendingActions { get; }
    DbSet<CmsMediaUsage> CmsMediaUsages { get; }
    DbSet<CmsWebhookSubscription> CmsWebhookSubscriptions { get; }
    DbSet<CmsWebhookDelivery> CmsWebhookDeliveries { get; }
    DbSet<RedirectRule> RedirectRules { get; }
    DbSet<RobotsTxt> RobotsTxts { get; }
    DbSet<AnalyticsEvent> AnalyticsEvents { get; }
    DbSet<CommentThread> CommentThreads { get; }
    DbSet<Comment> Comments { get; }
    DbSet<Reaction> Reactions { get; }
    DbSet<Rating> Ratings { get; }
    DbSet<CmsCustomDomain> CustomDomains { get; }
}
