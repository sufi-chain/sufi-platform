using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiCom.Chat.ConversationLinks;
using SufiChain.SufiPlatform.SufiCom.Chat.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;
using Volo.Abp.Modularity;
using Volo.Abp.Data;

using Volo.Abp.EntityFrameworkCore;
namespace SufiChain.SufiPlatform.SufiCom.Chat;

[DependsOn(
    typeof(SufiComChatDomainModule),
    typeof(AbpEntityFrameworkCoreModule)
)]
public class SufiComChatEntityFrameworkCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<SufiComChatDbContext>(options =>
        {
            options.AddDefaultRepositories();
            options.AddRepository<ChatSession, EfCoreChatSessionRepository>();
            options.AddRepository<ChatMessage, EfCoreSufiComChatMessageRepository>();
            options.AddRepository<ChatQuestionCard, EfCoreChatQuestionCardRepository>();
            options.AddRepository<ChatParticipant, EfCoreChatParticipantRepository>();
            options.AddRepository<ConversationLink, EfCoreConversationLinkRepository>();
            options.AddRepository<ChatUsageCounter, EfCoreChatUsageCounterRepository>();
            options.AddRepository<ChatAiUsageReservation, EfCoreChatAiUsageReservationRepository>();
        });

        Configure<AbpDbConnectionOptions>(options =>
        {
            options.Databases.Configure(SufiComChatDbProperties.ConnectionStringName, db =>
            {
                db.IsUsedByTenants = true;
            });
        });
    }
}
