using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Repositories;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Sessions;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot;

[DependsOn(
    typeof(SufiComChatBotDomainModule),
    typeof(AbpEntityFrameworkCoreModule)
)]
public class SufiComChatBotEntityFrameworkCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<ChatBotDbContext>(options =>
        {
            options.AddDefaultRepositories();
            options.AddRepository<BotDefinition, EfCoreBotDefinitionRepository>();
            options.AddRepository<BotIntakeFlow, EfCoreBotIntakeFlowRepository>();
            options.AddRepository<BotChannelBinding, EfCoreBotChannelBindingRepository>();
            options.AddRepository<BotSessionState, EfCoreBotSessionStateRepository>();
        });

        Configure<AbpDbConnectionOptions>(options =>
        {
            options.Databases.Configure(ChatBotDbProperties.ConnectionStringName, database =>
            {
                database.IsUsedByTenants = true;
            });
        });
    }
}
