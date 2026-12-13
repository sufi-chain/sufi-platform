using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Sessions;
using Volo.Abp.Data;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.MongoDB;

[ConnectionStringName(ChatBotDbProperties.ConnectionStringName)]
public class ChatBotMongoDbContext : AbpMongoDbContext, IChatBotMongoDbContext
{
    public IMongoCollection<BotDefinition> Definitions => Collection<BotDefinition>();

    public IMongoCollection<BotIntakeFlow> IntakeFlows => Collection<BotIntakeFlow>();

    public IMongoCollection<BotChannelBinding> ChannelBindings => Collection<BotChannelBinding>();

    public IMongoCollection<BotSessionState> SessionStates => Collection<BotSessionState>();

    protected override void CreateModel(IMongoModelBuilder modelBuilder)
    {
        base.CreateModel(modelBuilder);
        modelBuilder.ConfigureChatBot();
    }
}
