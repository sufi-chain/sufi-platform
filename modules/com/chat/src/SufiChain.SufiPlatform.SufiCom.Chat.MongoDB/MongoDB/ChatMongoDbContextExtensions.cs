using MongoDB.Bson;
using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiCom.Chat.ConversationLinks;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;
using Volo.Abp;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCom.Chat.MongoDB;

public static class ChatMongoDbContextExtensions
{
    public static void ConfigureChat(this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<ChatSession>(b =>
        {
            b.CollectionName = ChatDbProperties.DbTablePrefix + "Sessions";
        });

        builder.Entity<ChatMessage>(b =>
        {
            b.CollectionName = ChatDbProperties.DbTablePrefix + "Messages";
        });

        builder.Entity<ChatQuestionCard>(b =>
        {
            b.CollectionName = ChatDbProperties.DbTablePrefix + "QuestionCards";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("MessageId"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "UX_ComChat_QuestionCard_Tenant_Message",
                        Unique = true,
                        Background = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
            });
        });

        builder.Entity<ChatParticipant>(b =>
        {
            b.CollectionName = ChatDbProperties.DbTablePrefix + "Participants";
        });

        builder.Entity<ConversationLink>(b =>
        {
            b.CollectionName = ChatDbProperties.DbTablePrefix + "ConversationLinks";
        });

        builder.Entity<ChatUsageCounter>(b =>
        {
            b.CollectionName = ChatDbProperties.DbTablePrefix + "UsageDailyAggregates";
        });

        builder.Entity<ChatAiUsageReservation>(b =>
        {
            b.CollectionName = ChatDbProperties.DbTablePrefix + "AiUsageReservations";
        });
    }
}
