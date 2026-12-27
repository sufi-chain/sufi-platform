using MongoDB.Bson;
using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Presence;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;
using Volo.Abp;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.MongoDB;

public static class LiveChatMongoDbContextExtensions
{
    public static void ConfigureLiveChat(this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<LiveChatSessionProfile>(b =>
        {
            b.CollectionName = HelpDeskLiveChatDbProperties.DbTablePrefix + "SessionProfiles";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("ChatSessionId"),
                        new CreateIndexOptions<BsonDocument>
                        {
                            Name = "IX_LiveChatSessionProfile_ChatSessionId",
                            Background = true,
                            Unique = true,
                            PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                        }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("InboxId")
                            .Ascending("HandoffMode")
                            .Ascending("QueuedAt"),
                        new CreateIndexOptions { Name = "IX_LiveChatSessionProfile_Inbox_Mode_Queued", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("AssignedOperatorId"),
                        new CreateIndexOptions { Name = "IX_LiveChatSessionProfile_Operator", Background = true }));
            });
        });

        builder.Entity<LiveChatHandoffAudit>(b =>
        {
            b.CollectionName = HelpDeskLiveChatDbProperties.DbTablePrefix + "HandoffAudits";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("SessionProfileId")
                            .Ascending("OccurredAt"),
                        new CreateIndexOptions { Name = "IX_LiveChatHandoffAudit_Session_Occurred", Background = true }));
            });
        });

        builder.Entity<LiveChatInboxConfig>(b =>
        {
            b.CollectionName = HelpDeskLiveChatDbProperties.DbTablePrefix + "InboxConfigs";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Ascending("EmbedToken"),
                        new CreateIndexOptions<BsonDocument>
                        {
                            Name = "IX_LiveChatInboxConfig_Tenant_EmbedToken",
                            Background = true,
                            Unique = true,
                            PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                        }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("ProjectId"),
                        new CreateIndexOptions { Name = "IX_LiveChatInboxConfig_ProjectId", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("ProjectId")
                            .Ascending("Slug"),
                        new CreateIndexOptions<BsonDocument>
                        {
                            Name = "IX_LiveChatInboxConfig_Project_Slug",
                            Background = true,
                            Unique = true,
                            PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                        }));
            });
        });

        builder.Entity<OperatorPresence>(b =>
        {
            b.CollectionName = HelpDeskLiveChatDbProperties.DbTablePrefix + "OperatorPresence";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Ascending("OperatorUserId"),
                        new CreateIndexOptions { Name = "IX_OperatorPresence_Tenant_Operator", Background = true, Unique = true }));
            });
        });
    }
}
