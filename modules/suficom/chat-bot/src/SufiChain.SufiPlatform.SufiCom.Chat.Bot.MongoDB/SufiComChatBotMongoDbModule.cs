using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.MongoDB;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Repositories;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Sessions;
using Volo.Abp.Modularity;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot;

[DependsOn(
    typeof(SufiComChatBotDomainModule),
    typeof(AbpMongoDbModule)
)]
public class SufiComChatBotMongoDbModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddMongoDbContext<ChatBotMongoDbContext>(options =>
        {
            options.AddDefaultRepositories();
            options.AddRepository<BotDefinition, MongoBotDefinitionRepository>();
            options.AddRepository<BotIntakeFlow, MongoBotIntakeFlowRepository>();
            options.AddRepository<BotChannelBinding, MongoBotChannelBindingRepository>();
            options.AddRepository<BotSessionState, MongoBotSessionStateRepository>();
        });
    }
}
