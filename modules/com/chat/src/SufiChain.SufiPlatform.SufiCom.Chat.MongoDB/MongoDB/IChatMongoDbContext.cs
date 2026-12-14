using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiCom.Chat.ConversationLinks;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;
using Volo.Abp.Data;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCom.Chat.MongoDB;

[ConnectionStringName(ChatDbProperties.ConnectionStringName)]
public interface IChatMongoDbContext : IAbpMongoDbContext
{
    IMongoCollection<ChatSession> ChatSessions { get; }

    IMongoCollection<ChatMessage> Messages { get; }

    IMongoCollection<ChatQuestionCard> QuestionCards { get; }

    IMongoCollection<ChatParticipant> Participants { get; }

    IMongoCollection<ConversationLink> ConversationLinks { get; }

    IMongoCollection<ChatUsageCounter> UsageCounters { get; }

    IMongoCollection<ChatAiUsageReservation> AiUsageReservations { get; }
}
