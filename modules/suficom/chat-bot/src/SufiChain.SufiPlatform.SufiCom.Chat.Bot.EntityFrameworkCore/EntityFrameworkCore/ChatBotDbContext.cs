using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Sessions;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.EntityFrameworkCore;

[ConnectionStringName(ChatBotDbProperties.ConnectionStringName)]
public class ChatBotDbContext : AbpDbContext<ChatBotDbContext>, IChatBotDbContext
{
    public DbSet<BotDefinition> Definitions { get; set; } = null!;

    public DbSet<BotIntakeFlow> IntakeFlows { get; set; } = null!;

    public DbSet<BotChannelBinding> ChannelBindings { get; set; } = null!;

    public DbSet<BotSessionState> SessionStates { get; set; } = null!;

    public ChatBotDbContext(DbContextOptions<ChatBotDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ConfigureChatBot();
    }
}
