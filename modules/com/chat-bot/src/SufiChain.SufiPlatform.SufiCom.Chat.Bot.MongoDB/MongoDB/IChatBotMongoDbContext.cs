using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Sessions;
using Volo.Abp.Data;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.MongoDB;

[ConnectionStringName(ChatBotDbProperties.ConnectionStringName)]
public interface IChatBotMongoDbContext : IAbpMongoDbContext
{
    IMongoCollection<BotDefinition> Definitions { get; }

    IMongoCollection<BotIntakeFlow> IntakeFlows { get; }

    IMongoCollection<BotChannelBinding> ChannelBindings { get; }

    IMongoCollection<BotSessionState> SessionStates { get; }
}
