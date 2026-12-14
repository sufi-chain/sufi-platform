using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Chat.ConversationLinks;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiCom.Chat.EntityFrameworkCore;

[ConnectionStringName(SufiComChatDbProperties.ConnectionStringName)]
public interface ISufiComChatDbContext : IEfCoreDbContext
{
    DbSet<ChatSession> ChatSessions { get; }

    DbSet<ChatMessage> Messages { get; }

    DbSet<ChatQuestionCard> QuestionCards { get; }

    DbSet<ChatParticipant> Participants { get; }

    DbSet<ConversationLink> ConversationLinks { get; }

    DbSet<ChatUsageCounter> UsageCounters { get; }

    DbSet<ChatAiUsageReservation> AiUsageReservations { get; }
}
