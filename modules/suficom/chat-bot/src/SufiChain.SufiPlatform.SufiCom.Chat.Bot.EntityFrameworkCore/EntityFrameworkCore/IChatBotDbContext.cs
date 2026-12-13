using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Sessions;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.EntityFrameworkCore;

[ConnectionStringName(ChatBotDbProperties.ConnectionStringName)]
public interface IChatBotDbContext : IEfCoreDbContext
{
    DbSet<BotDefinition> Definitions { get; }

    DbSet<BotIntakeFlow> IntakeFlows { get; }

    DbSet<BotChannelBinding> ChannelBindings { get; }

    DbSet<BotSessionState> SessionStates { get; }
}
