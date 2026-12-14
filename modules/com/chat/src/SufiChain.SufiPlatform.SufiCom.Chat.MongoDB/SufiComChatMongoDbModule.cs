using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiCom.Chat.ConversationLinks;
using SufiChain.SufiPlatform.SufiCom.Chat.MongoDB;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;
using Volo.Abp;
using Volo.Abp.Modularity;

using Volo.Abp.MongoDB;
namespace SufiChain.SufiPlatform.SufiCom.Chat;

[DependsOn(
    typeof(SufiComChatDomainModule),
    typeof(AbpMongoDbModule)
)]
public class SufiComChatMongoDbModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddMongoDbContext<ChatMongoDbContext>(options =>
        {
            options.AddDefaultRepositories();
            options.AddRepository<ChatSession, MongoChatSessionRepository>();
            options.AddRepository<ChatMessage, MongoChatMessageRepository>();
            options.AddRepository<ChatQuestionCard, MongoChatQuestionCardRepository>();
            options.AddRepository<ChatParticipant, MongoChatParticipantRepository>();
            options.AddRepository<ConversationLink, MongoConversationLinkRepository>();
            options.AddRepository<ChatUsageCounter, MongoChatUsageCounterRepository>();
            options.AddRepository<ChatAiUsageReservation, MongoChatAiUsageReservationRepository>();
        });
    }

    public override async Task OnApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        await context.ServiceProvider
            .GetRequiredService<ChatMongoDbIndexesInitializer>()
            .CreateIndexesAsync();
    }
}
