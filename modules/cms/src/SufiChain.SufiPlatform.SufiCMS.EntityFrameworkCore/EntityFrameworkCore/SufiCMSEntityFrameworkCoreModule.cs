using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiCMS.Analytics;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using SufiChain.SufiPlatform.SufiCMS.Engagement;
using SufiChain.SufiPlatform.SufiCMS.EntityFrameworkCore.Repositories;
using SufiChain.SufiPlatform.SufiCMS.Media;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.PendingActions;
using SufiChain.SufiPlatform.SufiCMS.Seo;
using SufiChain.SufiPlatform.SufiCMS.Site;
using SufiChain.SufiPlatform.SufiCMS.Webhooks;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCMS.EntityFrameworkCore;

[DependsOn(typeof(SufiCMSDomainModule), typeof(AbpEntityFrameworkCoreModule))]
public class SufiCMSEntityFrameworkCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<CMSDbContext>(options =>
        {
            options.AddDefaultRepositories(includeAllEntities: true);
            options.AddRepository<Page, EfCorePageRepository>();
            options.AddRepository<PageRevision, EfCorePageRevisionRepository>();
            options.AddRepository<CmsPreviewShareToken, EfCoreCmsPreviewShareTokenRepository>();
            options.AddRepository<SiteSettings, EfCoreSiteSettingsRepository>();
            options.AddRepository<CmsPendingAction, EfCoreCmsPendingActionRepository>();
            options.AddRepository<CmsMediaUsage, EfCoreCmsMediaUsageRepository>();
            options.AddRepository<CmsWebhookSubscription, EfCoreCmsWebhookSubscriptionRepository>();
            options.AddRepository<CmsWebhookDelivery, EfCoreCmsWebhookDeliveryRepository>();
            options.AddRepository<RedirectRule, EfCoreRedirectRuleRepository>();
            options.AddRepository<RobotsTxt, EfCoreRobotsTxtRepository>();
            options.AddRepository<AnalyticsEvent, EfCoreAnalyticsEventRepository>();
            options.AddRepository<CommentThread, EfCoreCommentThreadRepository>();
            options.AddRepository<Comment, EfCoreCommentRepository>();
            options.AddRepository<Reaction, EfCoreReactionRepository>();
            options.AddRepository<Rating, EfCoreRatingRepository>();
            options.AddRepository<CmsCustomDomain, EfCoreCmsCustomDomainRepository>();
        });
    }
}
