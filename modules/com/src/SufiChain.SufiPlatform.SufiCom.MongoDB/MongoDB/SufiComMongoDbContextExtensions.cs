using MongoDB.Bson;
using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiCom.Connections;
using SufiChain.SufiPlatform.SufiCom.Inbox;
using SufiChain.SufiPlatform.SufiCom.Communication.Entities;
using SufiChain.SufiPlatform.SufiCom.Templates;
using Volo.Abp;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCom.MongoDB;

public static class SufiComMongoDbContextExtensions
{
    public static void ConfigureSufiCom(this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<ChannelMessageAudit>(b =>
        {
            b.CollectionName = SufiComDbProperties.DbTablePrefix + "ChannelMessageAudits";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Descending("CreationTime"),
                        new CreateIndexOptions { Name = "IX_ChannelMessageAudit_Tenant_CreationTime", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Ascending("NotificationId"),
                        new CreateIndexOptions { Name = "IX_ChannelMessageAudit_Tenant_NotificationId", Background = true }));
            });
        });

        builder.Entity<ChannelMessageStatsDaily>(b =>
        {
            b.CollectionName = SufiComDbProperties.DbTablePrefix + "ChannelMessageStatsDaily";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Ascending("StatDate")
                            .Ascending("Channel"),
                        new CreateIndexOptions { Name = "IX_ChannelMessageStatsDaily_Tenant_Date_Channel", Background = true, Unique = true }));
            });
        });

        builder.Entity<MessageTemplate>(b =>
        {
            b.CollectionName = SufiComDbProperties.DbTablePrefix + "MessageTemplates";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TemplateKey")
                            .Ascending("Culture")
                            .Ascending("TenantId"),
                        new CreateIndexOptions<BsonDocument>
                        {
                            Name = "IX_MessageTemplate_Key_Culture_Tenant",
                            Background = true,
                            Unique = true,
                            PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                        }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("TemplateKey"),
                        new CreateIndexOptions { Name = "IX_MessageTemplate_Key", Background = true }));
            });
        });

        builder.Entity<InboxNotification>(b =>
        {
            b.CollectionName = SufiComDbProperties.DbTablePrefix + "InboxNotifications";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Ascending("UserId")
                            .Ascending("IsRead"),
                        new CreateIndexOptions { Name = "IX_InboxNotification_Tenant_User_Read", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("NotificationId"),
                        new CreateIndexOptions { Name = "IX_InboxNotification_NotificationId", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Ascending("NotificationId")
                            .Ascending("UserId"),
                        new CreateIndexOptions
                        {
                            Name = "UX_InboxNotification_Tenant_Notification_User",
                            Background = true,
                            Unique = true
                        }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Descending("CreationTime"),
                       new CreateIndexOptions { Name = "IX_InboxNotification_CreationTime", Background = true }));
           });
       });

        builder.Entity<TelegramBotConnection>(b =>
        {
            b.CollectionName = SufiComDbProperties.DbTablePrefix + "TelegramBotConnections";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("TenantId"),
                        new CreateIndexOptions { Name = "IX_TelegramBotConnection_Tenant", Background = true }));
            });
        });

        builder.Entity<TelegramConnection>(b =>
        {
            b.CollectionName = SufiComDbProperties.DbTablePrefix + "TelegramConnections";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("TenantId"),
                        new CreateIndexOptions { Name = "IX_TelegramConnection_Tenant", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Ascending("IsDefaultOutbound"),
                        new CreateIndexOptions { Name = "IX_TelegramConnection_Tenant_Default", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("ForeignSessionKey"),
                        new CreateIndexOptions { Name = "IX_TelegramConnection_ForeignSessionKey", Background = true }));
           });
       });

        builder.Entity<TelegramConnectionRateLimit>(b =>
        {
            b.CollectionName = SufiComDbProperties.DbTablePrefix + "TelegramConnectionRateLimits";
            b.ConfigureIndexes(indexes =>
            {
                // One row per (ConnectionId, Date). Partial filter excludes soft-deleted docs if
                // the host enables ABP soft-delete on this aggregate later.
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("ConnectionId")
                            .Ascending("Date"),
                        new CreateIndexOptions<BsonDocument>
                        {
                            Name = "IX_TelegramConnectionRateLimit_Connection_Date",
                            Background = true,
                            Unique = true
                        }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Ascending("Date"),
                        new CreateIndexOptions { Name = "IX_TelegramConnectionRateLimit_Tenant_Date", Background = true }));
            });
        });

        builder.ConfigureBusinessChannels();
   }
}
