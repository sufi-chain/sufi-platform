using MongoDB.Bson;
using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiCMS;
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
        builder.Entity<Page>(b =>
        {
            b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "Contents";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("Kind").Ascending("Slug"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_Page_TenantId_Kind_Slug",
                        Unique = true,
                        Background = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("Kind").Ascending("Status"),
                    new CreateIndexOptions { Name = "IX_Page_TenantId_Kind_Status", Background = true }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Descending("LastModificationTime"),
                    new CreateIndexOptions { Name = "IX_Page_TenantId_LastModificationTime", Background = true }));
            });
        });
        builder.Entity<PageRevision>(b => b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "PageRevisions");
        builder.Entity<CmsPreviewShareToken>(b =>
        {
            b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "PreviewShareTokens";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TokenHash"),
                    new CreateIndexOptions { Name = "IX_PreviewShareToken_TokenHash", Unique = true, Background = true }));
            });
        });
        builder.Entity<SiteSettings>(b =>
        {
            b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "SiteSettings";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_SiteSettings_TenantId",
                        Unique = true,
                        Background = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
            });
        });
        builder.Entity<CmsPendingAction>(b => b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "PendingActions");
        builder.Entity<CmsMediaUsage>(b =>
        {
            b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "MediaUsages";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantId")
                        .Ascending("PageId")
                        .Ascending("Culture")
                        .Ascending("FileId")
                        .Ascending("Kind"),
                    new CreateIndexOptions { Name = "IX_MediaUsage_Identity", Unique = true, Background = true }));
            });
        });
        builder.Entity<CmsWebhookSubscription>(b => b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "WebhookSubscriptions");
        builder.Entity<CmsWebhookDelivery>(b => b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "WebhookDeliveries");
        builder.Entity<RedirectRule>(b =>
        {
            b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "RedirectRules";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("FromPath"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_RedirectRule_TenantId_FromPath",
                        Unique = true,
                        Background = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
            });
        });
        builder.Entity<RobotsTxt>(b => b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "RobotsTxt");
        builder.Entity<AnalyticsEvent>(b => b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "AnalyticsEvents");
        builder.Entity<CommentThread>(b =>
        {
            b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "CommentThreads";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("TargetType").Ascending("TargetId"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_CommentThread_TenantId_TargetType_TargetId",
                        Unique = true,
                        Background = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
            });
        });
        builder.Entity<Comment>(b => b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "Comments");
        builder.Entity<Reaction>(b =>
        {
            b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "Reactions";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("PageId").Ascending("Kind"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_Reaction_TenantId_PageId_Kind",
                        Unique = true,
                        Background = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
            });
        });
        builder.Entity<Rating>(b =>
        {
            b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "Ratings";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantId")
                        .Ascending("PageId")
                        .Ascending("UserId")
                        .Ascending("SessionKey"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_Rating_TenantId_PageId_UserId_SessionKey",
                        Unique = true,
                        Background = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
            });
        });
        builder.Entity<CmsCustomDomain>(b =>
        {
            b.CollectionName = SufiCMSDbProperties.DbTablePrefix + "CustomDomains";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("Host"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_CustomDomain_Host_Verified",
                        Unique = true,
                        Background = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.And(
                            Builders<BsonDocument>.Filter.Eq("IsDeleted", false),
                            Builders<BsonDocument>.Filter.Eq("Status", (int)CmsCustomDomainStatus.Verified))
                    }));
            });
        });
    }
}
