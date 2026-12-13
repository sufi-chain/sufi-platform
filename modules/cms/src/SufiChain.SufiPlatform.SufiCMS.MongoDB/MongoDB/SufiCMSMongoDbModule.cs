using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiCMS.Analytics;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using SufiChain.SufiPlatform.SufiCMS.Engagement;
using SufiChain.SufiPlatform.SufiCMS.Media;
using SufiChain.SufiPlatform.SufiCMS.MongoDB.Repositories;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.PendingActions;
using SufiChain.SufiPlatform.SufiCMS.Seo;
using SufiChain.SufiPlatform.SufiCMS.Site;
using SufiChain.SufiPlatform.SufiCMS.Webhooks;
using Volo.Abp.Modularity;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCMS.MongoDB;

[DependsOn(typeof(SufiCMSDomainModule), typeof(AbpMongoDbModule))]
public class SufiCMSMongoDbModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddMongoDbContext<CMSMongoDbContext>(options =>
        {
            options.AddDefaultRepositories(includeAllEntities: true);
            options.AddRepository<Page, MongoPageRepository>();
            options.AddRepository<PageRevision, MongoPageRevisionRepository>();
            options.AddRepository<CmsPreviewShareToken, MongoCmsPreviewShareTokenRepository>();
            options.AddRepository<SiteSettings, MongoSiteSettingsRepository>();
            options.AddRepository<CmsPendingAction, MongoCmsPendingActionRepository>();
            options.AddRepository<CmsMediaUsage, MongoCmsMediaUsageRepository>();
            options.AddRepository<CmsWebhookSubscription, MongoCmsWebhookSubscriptionRepository>();
            options.AddRepository<CmsWebhookDelivery, MongoCmsWebhookDeliveryRepository>();
            options.AddRepository<RedirectRule, MongoRedirectRuleRepository>();
            options.AddRepository<RobotsTxt, MongoRobotsTxtRepository>();
            options.AddRepository<AnalyticsEvent, MongoAnalyticsEventRepository>();
            options.AddRepository<CommentThread, MongoCommentThreadRepository>();
            options.AddRepository<Comment, MongoCommentRepository>();
            options.AddRepository<Reaction, MongoReactionRepository>();
            options.AddRepository<Rating, MongoRatingRepository>();
            options.AddRepository<CmsCustomDomain, MongoCmsCustomDomainRepository>();
        });
    }
}
