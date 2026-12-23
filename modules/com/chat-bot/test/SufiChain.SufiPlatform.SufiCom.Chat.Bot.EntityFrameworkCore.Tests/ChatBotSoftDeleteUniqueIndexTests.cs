using System;
using System.IO;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Sessions;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot;

public class ChatBotSoftDeleteUniqueIndexTests
{
    [Fact]
    public void Bot_definition_slug_unique_index_filters_soft_deleted_rows()
    {
        AssertUniqueFilter(typeof(BotDefinition), new[] { "TenantId", "Slug" });
    }

    [Fact]
    public void Intake_flow_version_unique_index_filters_soft_deleted_rows()
    {
        AssertUniqueFilter(typeof(BotIntakeFlow), new[] { "TenantId", "BotDefinitionId", "Version" });
    }

    [Fact]
    public void Channel_binding_key_unique_index_filters_soft_deleted_rows()
    {
        AssertUniqueFilter(typeof(BotChannelBinding), new[] { "TenantId", "BindingKey" });
    }

    [Fact]
    public void Session_chat_session_unique_index_filters_soft_deleted_rows()
    {
        AssertUniqueFilter(typeof(BotSessionState), new[] { "TenantId", "ChatSessionId" });
    }

    [Fact]
    public void Mongo_bot_unique_indexes_filter_soft_deleted_rows()
    {
        var source = ReadModuleFile("chat-bot", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Bot.MongoDB", "MongoDB", "ChatBotMongoDbContextExtensions.cs");
        source.ShouldContain("UX_ChatBot_Definition_Tenant_Slug");
        source.ShouldContain("UX_ChatBot_Flow_Tenant_Bot_Version");
        source.ShouldContain("UX_ChatBot_Binding_Tenant_Key");
        source.ShouldContain("UX_ChatBot_Session_Tenant_ChatSession");
        source.ShouldContain("PartialFilterExpression = Builders<BsonDocument>.Filter.Eq(\"IsDeleted\", false)");
    }

    private static void AssertUniqueFilter(Type entityType, string[] properties)
    {
        var builder = new ModelBuilder();
        builder.ConfigureChatBot();
        var entity = builder.Model.FindEntityType(entityType);
        entity.ShouldNotBeNull();
        var index = entity!.GetIndexes().Single(candidate =>
            candidate.IsUnique &&
            candidate.Properties.Select(property => property.Name).SequenceEqual(properties));
        index.GetFilter().ShouldBe("[IsDeleted] = 0");
    }

    private static string ReadModuleFile(params string[] relativeParts)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            var candidate = Path.Combine(new[] { directory.FullName, "modules", "com" }.Concat(relativeParts).ToArray());
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(string.Join("/", relativeParts));
    }
}
