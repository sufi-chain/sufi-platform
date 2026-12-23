using Microsoft.EntityFrameworkCore;
using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Chat.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat;

public class ChatSoftDeleteUniqueIndexTests
{
    [Fact]
    public void Question_card_message_unique_index_filters_soft_deleted_rows()
    {
        var builder = new ModelBuilder();
        builder.ConfigureSufiComChat();
        var entity = builder.Model.FindEntityType(typeof(ChatQuestionCard));
        entity.ShouldNotBeNull();
        var index = entity!.GetIndexes().Single(candidate =>
            candidate.IsUnique &&
            candidate.Properties.Select(property => property.Name).SequenceEqual(new[] { "TenantId", "MessageId" }));
        index.GetFilter().ShouldBe("[IsDeleted] = 0");
    }

    [Fact]
    public void Assistant_operation_unique_index_filters_soft_deleted_rows()
    {
        var builder = new ModelBuilder();
        builder.ConfigureSufiComChat();
        var entity = builder.Model.FindEntityType(typeof(ChatMessage));
        entity.ShouldNotBeNull();
        var index = entity!.GetIndexes().Single(candidate =>
            candidate.IsUnique &&
            candidate.Properties.Select(property => property.Name).SequenceEqual(new[] { "AssistantOperationId", "AssistantPartIndex" }));
        index.GetFilter().ShouldBe("[AssistantOperationId] IS NOT NULL AND [IsDeleted] = 0");
    }

    [Fact]
    public void Mongo_question_card_unique_index_filters_soft_deleted_rows()
    {
        var source = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.MongoDB", "MongoDB", "ChatMongoDbContextExtensions.cs");
        source.ShouldContain("UX_ComChat_QuestionCard_Tenant_Message");
        source.ShouldContain("PartialFilterExpression = Builders<BsonDocument>.Filter.Eq(\"IsDeleted\", false)");

        var mongo = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.MongoDB", "MongoDB", "ChatMongoDbIndexesInitializer.cs");
        mongo.ShouldContain("Builders<ChatMessage>.Filter.Eq(x => x.IsDeleted, false)");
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
