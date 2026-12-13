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
public class CMSMongoDbContext : AbpMongoDbContext, ICMSMongoDbContext
{
    public IMongoCollection<Page> Pages => Collection<Page>();
    public IMongoCollection<PageRevision> PageRevisions => Collection<PageRevision>();
    public IMongoCollection<CmsPreviewShareToken> CmsPreviewShareTokens => Collection<CmsPreviewShareToken>();
    public IMongoCollection<SiteSettings> SiteSettings => Collection<SiteSettings>();
    public IMongoCollection<CmsPendingAction> CmsPendingActions => Collection<CmsPendingAction>();
    public IMongoCollection<CmsMediaUsage> CmsMediaUsages => Collection<CmsMediaUsage>();
    public IMongoCollection<CmsWebhookSubscription> CmsWebhookSubscriptions => Collection<CmsWebhookSubscription>();
    public IMongoCollection<CmsWebhookDelivery> CmsWebhookDeliveries => Collection<CmsWebhookDelivery>();
    public IMongoCollection<RedirectRule> RedirectRules => Collection<RedirectRule>();
    public IMongoCollection<RobotsTxt> RobotsTxts => Collection<RobotsTxt>();
    public IMongoCollection<AnalyticsEvent> AnalyticsEvents => Collection<AnalyticsEvent>();
    public IMongoCollection<CommentThread> CommentThreads => Collection<CommentThread>();
    public IMongoCollection<Comment> Comments => Collection<Comment>();
    public IMongoCollection<Reaction> Reactions => Collection<Reaction>();
    public IMongoCollection<Rating> Ratings => Collection<Rating>();
    public IMongoCollection<CmsCustomDomain> CustomDomains => Collection<CmsCustomDomain>();

    protected override void CreateModel(IMongoModelBuilder modelBuilder)
    {
        base.CreateModel(modelBuilder);

        modelBuilder.ConfigureSufiCMS();
    }
}
