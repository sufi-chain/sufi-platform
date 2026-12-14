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
public class SufiComChatDbContext : AbpDbContext<SufiComChatDbContext>, ISufiComChatDbContext
{
    public DbSet<ChatSession> ChatSessions { get; set; }

    public DbSet<ChatMessage> Messages { get; set; }

    public DbSet<ChatQuestionCard> QuestionCards { get; set; } = null!;

    public DbSet<ChatParticipant> Participants { get; set; }

    public DbSet<ConversationLink> ConversationLinks { get; set; }

    public DbSet<ChatUsageCounter> UsageCounters { get; set; }

    public DbSet<ChatAiUsageReservation> AiUsageReservations { get; set; }

    public SufiComChatDbContext(DbContextOptions<SufiComChatDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ConfigureSufiComChat(Database.ProviderName);
    }
}
