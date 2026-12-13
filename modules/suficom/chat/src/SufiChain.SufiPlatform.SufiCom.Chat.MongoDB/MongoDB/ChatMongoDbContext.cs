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
public class ChatMongoDbContext : AbpMongoDbContext, IChatMongoDbContext
{
    public IMongoCollection<ChatSession> ChatSessions => Collection<ChatSession>();

    public IMongoCollection<ChatMessage> Messages => Collection<ChatMessage>();

    public IMongoCollection<ChatQuestionCard> QuestionCards => Collection<ChatQuestionCard>();

    public IMongoCollection<ChatParticipant> Participants => Collection<ChatParticipant>();

    public IMongoCollection<ConversationLink> ConversationLinks => Collection<ConversationLink>();

    public IMongoCollection<ChatUsageCounter> UsageCounters => Collection<ChatUsageCounter>();

    public IMongoCollection<ChatAiUsageReservation> AiUsageReservations => Collection<ChatAiUsageReservation>();

    protected override void CreateModel(IMongoModelBuilder modelBuilder)
    {
        base.CreateModel(modelBuilder);

        modelBuilder.ConfigureChat();
    }
}
