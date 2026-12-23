using MongoDB.Bson;
using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Sessions;
using Volo.Abp;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.MongoDB;

public static class ChatBotMongoDbContextExtensions
{
    public static void ConfigureChatBot(this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<BotDefinition>(b =>
        {
            b.CollectionName = ChatBotDbProperties.DbTablePrefix + "Definitions";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("Slug"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "UX_ChatBot_Definition_Tenant_Slug",
                        Unique = true,
                        Background = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
            });
        });

        builder.Entity<BotIntakeFlow>(b =>
        {
            b.CollectionName = ChatBotDbProperties.DbTablePrefix + "IntakeFlows";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("BotDefinitionId").Ascending("Version"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "UX_ChatBot_Flow_Tenant_Bot_Version",
                        Unique = true,
                        Background = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
            });
        });

        builder.Entity<BotChannelBinding>(b =>
        {
            b.CollectionName = ChatBotDbProperties.DbTablePrefix + "ChannelBindings";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("BindingKey"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "UX_ChatBot_Binding_Tenant_Key",
                        Unique = true,
                        Background = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("ExternalBotId"),
                    new CreateIndexOptions { Name = "IX_ChatBot_Binding_Tenant_ExternalBot", Background = true }));
            });
        });

        builder.Entity<BotSessionState>(b =>
        {
            b.CollectionName = ChatBotDbProperties.DbTablePrefix + "SessionStates";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("ChatSessionId"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "UX_ChatBot_Session_Tenant_ChatSession",
                        Unique = true,
                        Background = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
            });
        });
    }
}
