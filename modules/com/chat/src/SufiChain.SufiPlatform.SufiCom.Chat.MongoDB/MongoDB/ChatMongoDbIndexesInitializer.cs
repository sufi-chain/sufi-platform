using MongoDB.Bson;
using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiCom.Chat.ConversationLinks;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCom.Chat.MongoDB;

public class ChatMongoDbIndexesInitializer : ITransientDependency
{
    protected IMongoDbContextProvider<ChatMongoDbContext> DbContextProvider { get; }

    public ChatMongoDbIndexesInitializer(IMongoDbContextProvider<ChatMongoDbContext> dbContextProvider)
    {
        DbContextProvider = dbContextProvider;
    }

    public virtual async Task CreateIndexesAsync(CancellationToken cancellationToken = default)
    {
        var dbContext = await DbContextProvider.GetDbContextAsync();

        await CreateSessionIndexesAsync(dbContext.ChatSessions, cancellationToken);
        await CreateMessageIndexesAsync(dbContext.Messages, cancellationToken);
        await CreateParticipantIndexesAsync(dbContext.Participants, cancellationToken);
        await CreateConversationLinkIndexesAsync(dbContext.ConversationLinks, cancellationToken);
        await CreateUsageCounterIndexesAsync(dbContext.UsageCounters, cancellationToken);
        await CreateAiUsageReservationIndexesAsync(dbContext.AiUsageReservations, cancellationToken);
    }

    protected virtual async Task CreateSessionIndexesAsync(
        IMongoCollection<ChatSession> collection,
        CancellationToken cancellationToken)
    {
        await collection.Indexes.CreateManyAsync(
            new[]
            {
                new CreateIndexModel<ChatSession>(
                    Builders<ChatSession>.IndexKeys
                        .Ascending(x => x.TenantId)
                        .Ascending(x => x.Status)
                        .Descending(x => x.LastMessageTime)),
                new CreateIndexModel<ChatSession>(
                    Builders<ChatSession>.IndexKeys
                        .Ascending(x => x.TenantId)
                        .Ascending(x => x.AccessMode)
                        .Descending(x => x.LastMessageTime)),
                new CreateIndexModel<ChatSession>(
                    Builders<ChatSession>.IndexKeys.Descending(x => x.LastMessageTime)),
                new CreateIndexModel<ChatSession>(
                    Builders<ChatSession>.IndexKeys
                        .Ascending(x => x.TenantId)
                        .Ascending(x => x.ContactId))
            },
            cancellationToken);
    }

    protected virtual async Task CreateMessageIndexesAsync(
        IMongoCollection<ChatMessage> collection,
        CancellationToken cancellationToken)
    {
        await DropUnsupportedAssistantOperationIndexesAsync(collection, cancellationToken);
        await collection.Indexes.CreateManyAsync(
            new[]
            {
                new CreateIndexModel<ChatMessage>(
                    Builders<ChatMessage>.IndexKeys
                        .Ascending(x => x.SessionId)
                        .Ascending(x => x.CreationTime)),
                new CreateIndexModel<ChatMessage>(
                    Builders<ChatMessage>.IndexKeys
                        .Ascending(x => x.TenantId)
                        .Ascending(x => x.SessionId)
                        .Ascending(x => x.CreationTime)),
                new CreateIndexModel<ChatMessage>(
                    Builders<ChatMessage>.IndexKeys
                        .Ascending(x => x.AssistantOperationId)
                        .Ascending(x => x.AssistantPartIndex),
                    new CreateIndexOptions<ChatMessage>
                    {
                        Name = AssistantOperationIndexName,
                        Unique = true,
                        PartialFilterExpression = AssistantOperationPartialFilter()
                    })
            },
            cancellationToken);
    }

    public const string AssistantOperationIndexName = "IX_Messages_AssistantOperation";

    /// <summary>
    /// Mongo partial indexes reject $ne. The operation id is stored as binary when the turn exists,
    /// and ordinary messages leave the field null, so $exists plus $type keeps them out of the unique index.
    /// </summary>
    public static FilterDefinition<ChatMessage> AssistantOperationPartialFilter()
    {
        return Builders<ChatMessage>.Filter.And(
            Builders<ChatMessage>.Filter.Exists(x => x.AssistantOperationId),
            Builders<ChatMessage>.Filter.Type(x => x.AssistantOperationId, BsonType.Binary),
            Builders<ChatMessage>.Filter.Eq(x => x.IsDeleted, false));
    }

    protected virtual async Task DropUnsupportedAssistantOperationIndexesAsync(
        IMongoCollection<ChatMessage> collection,
        CancellationToken cancellationToken)
    {
        var cursor = await collection.Indexes.ListAsync(cancellationToken);
        var indexes = await cursor.ToListAsync(cancellationToken);
        foreach (var index in indexes)
        {
            var description = index.ToString();
            if (description == null ||
                !description.Contains("AssistantOperationId", StringComparison.Ordinal) ||
                !description.Contains("$ne", StringComparison.Ordinal))
            {
                continue;
            }

            await collection.Indexes.DropOneAsync(index.GetValue("name").AsString, cancellationToken);
        }
    }

    protected virtual async Task CreateParticipantIndexesAsync(
        IMongoCollection<ChatParticipant> collection,
        CancellationToken cancellationToken)
    {
        await collection.Indexes.CreateManyAsync(
            new[]
            {
                new CreateIndexModel<ChatParticipant>(
                    Builders<ChatParticipant>.IndexKeys
                        .Ascending(x => x.TenantId)
                        .Ascending(x => x.SessionId)
                        .Ascending(x => x.UserId)),
                new CreateIndexModel<ChatParticipant>(
                    Builders<ChatParticipant>.IndexKeys
                        .Ascending(x => x.TenantId)
                        .Ascending(x => x.SessionId)
                        .Ascending(x => x.AnonymousVisitorId)),
                new CreateIndexModel<ChatParticipant>(
                    Builders<ChatParticipant>.IndexKeys
                        .Ascending(x => x.TenantId)
                        .Ascending(x => x.UserId)
                        .Ascending(x => x.LeftAt))
            },
            cancellationToken);
    }

    protected virtual async Task CreateConversationLinkIndexesAsync(
        IMongoCollection<ConversationLink> collection,
        CancellationToken cancellationToken)
    {
        await collection.Indexes.CreateManyAsync(
            new[]
            {
                new CreateIndexModel<ConversationLink>(Builders<ConversationLink>.IndexKeys.Ascending(x => x.SessionId)),
                new CreateIndexModel<ConversationLink>(
                    Builders<ConversationLink>.IndexKeys
                        .Ascending(x => x.LinkedEntityType)
                        .Ascending(x => x.LinkedEntityId)),
                new CreateIndexModel<ConversationLink>(
                    Builders<ConversationLink>.IndexKeys
                        .Ascending(x => x.TenantId)
                        .Ascending(x => x.LinkedEntityType)
                        .Ascending(x => x.LinkedEntityId))
            },
            cancellationToken);
    }

    protected virtual async Task CreateUsageCounterIndexesAsync(
        IMongoCollection<ChatUsageCounter> collection,
        CancellationToken cancellationToken)
    {
        await collection.Indexes.CreateManyAsync(
            new[]
            {
                new CreateIndexModel<ChatUsageCounter>(
                    Builders<ChatUsageCounter>.IndexKeys
                        .Ascending(x => x.TenantId)
                        .Ascending(x => x.CounterKey)
                        .Ascending(x => x.Period)
                        .Ascending(x => x.PeriodStart),
                    new CreateIndexOptions { Unique = true }),
                new CreateIndexModel<ChatUsageCounter>(
                    Builders<ChatUsageCounter>.IndexKeys
                        .Ascending(x => x.TenantId)
                        .Ascending(x => x.PeriodStart))
            },
            cancellationToken);
    }

    protected virtual async Task CreateAiUsageReservationIndexesAsync(
        IMongoCollection<ChatAiUsageReservation> collection,
        CancellationToken cancellationToken)
    {
        await collection.Indexes.CreateManyAsync(
            new[]
            {
                new CreateIndexModel<ChatAiUsageReservation>(
                    Builders<ChatAiUsageReservation>.IndexKeys
                        .Ascending(x => x.TenantId)
                        .Ascending(x => x.ReservedAt)),
                new CreateIndexModel<ChatAiUsageReservation>(
                    Builders<ChatAiUsageReservation>.IndexKeys
                        .Ascending(x => x.TenantId)
                        .Ascending(x => x.SessionId)
                        .Ascending(x => x.OperationKind)
                        .Ascending(x => x.ReservedAt)),
                new CreateIndexModel<ChatAiUsageReservation>(
                    Builders<ChatAiUsageReservation>.IndexKeys
                        .Ascending(x => x.SessionId)
                        .Ascending(x => x.OperationKind)
                        .Ascending(x => x.Status)),
                new CreateIndexModel<ChatAiUsageReservation>(
                    Builders<ChatAiUsageReservation>.IndexKeys
                        .Ascending(x => x.OperatorUserId)
                        .Ascending(x => x.OperationKind)
                        .Ascending(x => x.ReservedAt)),
                new CreateIndexModel<ChatAiUsageReservation>(
                    Builders<ChatAiUsageReservation>.IndexKeys
                        .Ascending(x => x.TenantId)
                        .Ascending(x => x.OperationKind)
                        .Ascending(x => x.RecordedAt))
            },
            cancellationToken);
    }
}
