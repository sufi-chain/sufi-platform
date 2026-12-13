using MongoDB.Driver;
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
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCMS.MongoDB;

[ConnectionStringName(SufiCMSDbProperties.ConnectionStringName)]
public interface ICMSMongoDbContext : IAbpMongoDbContext
{
    IMongoCollection<Page> Pages { get; }
    IMongoCollection<PageRevision> PageRevisions { get; }
    IMongoCollection<CmsPreviewShareToken> CmsPreviewShareTokens { get; }
    IMongoCollection<SiteSettings> SiteSettings { get; }
    IMongoCollection<CmsPendingAction> CmsPendingActions { get; }
    IMongoCollection<CmsMediaUsage> CmsMediaUsages { get; }
    IMongoCollection<CmsWebhookSubscription> CmsWebhookSubscriptions { get; }
    IMongoCollection<CmsWebhookDelivery> CmsWebhookDeliveries { get; }
    IMongoCollection<RedirectRule> RedirectRules { get; }
    IMongoCollection<RobotsTxt> RobotsTxts { get; }
    IMongoCollection<AnalyticsEvent> AnalyticsEvents { get; }
    IMongoCollection<CommentThread> CommentThreads { get; }
    IMongoCollection<Comment> Comments { get; }
    IMongoCollection<Reaction> Reactions { get; }
    IMongoCollection<Rating> Ratings { get; }
    IMongoCollection<CmsCustomDomain> CustomDomains { get; }
}
