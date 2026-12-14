using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiCom.Connections;
using SufiChain.SufiPlatform.SufiCom.Inbox;
using SufiChain.SufiPlatform.SufiCom.Communication.Entities;
using SufiChain.SufiPlatform.SufiCom.MongoDB.Repositories;
using SufiChain.SufiPlatform.SufiCom.Repositories;
using SufiChain.SufiPlatform.SufiCom.Templates;
using Volo.Abp.Modularity;

using Volo.Abp.MongoDB;
namespace SufiChain.SufiPlatform.SufiCom.MongoDB;

[DependsOn(
    typeof(SufiComDomainModule),
    typeof(AbpMongoDbModule)
)]
public class SufiComMongoDbModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddMongoDbContext<SufiComMongoDbContext>(options =>
        {
            options.AddDefaultRepositories();
            options.AddRepository<MessageTemplate, MongoDbMessageTemplateRepository>();
            options.AddRepository<InboxNotification, MongoInboxNotificationRepository>();
            options.AddRepository<ChannelMessageAudit, MongoChannelMessageAuditRepository>();
            options.AddRepository<ChannelMessageStatsDaily, MongoChannelMessageStatsDailyRepository>();
            options.AddRepository<TelegramConnection, MongoTelegramConnectionRepository>();
            options.AddRepository<TelegramConnectionRateLimit, MongoTelegramConnectionRateLimitRepository>();
        });
    }
}
