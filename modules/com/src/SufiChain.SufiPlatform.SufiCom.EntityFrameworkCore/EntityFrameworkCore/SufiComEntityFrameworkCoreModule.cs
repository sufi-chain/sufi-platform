using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiCom.Connections;
using SufiChain.SufiPlatform.SufiCom.Inbox;
using SufiChain.SufiPlatform.SufiCom.Communication.Entities;
using SufiChain.SufiPlatform.SufiCom.Communication.Repositories;
using SufiChain.SufiPlatform.SufiCom.Repositories;
using SufiChain.SufiPlatform.SufiCom.Templates;
using Volo.Abp.Modularity;
using Volo.Abp.Data;
using SufiChain.SufiPlatform.SufiCom.EntityFrameworkCore.Repositories;

using Volo.Abp.EntityFrameworkCore;
namespace SufiChain.SufiPlatform.SufiCom.EntityFrameworkCore;

[DependsOn(
    typeof(SufiComDomainModule),
    typeof(AbpEntityFrameworkCoreModule)
)]
public class SufiComEntityFrameworkCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<SufiComDbContext>(options =>
        {
            // ChannelConnector is a child entity, not an aggregate. Visitor chat resolves
            // IRepository<ChannelConnector, Guid> from ChannelAccountBindingLookup, so every
            // entity on this context needs a default repository.
            options.AddDefaultRepositories<ISufiComDbContext>(includeAllEntities: true);
            options.AddRepository<MessageTemplate, EfCoreMessageTemplateRepository>();
            options.AddRepository<InboxNotification, EfCoreInboxNotificationRepository>();
            options.AddRepository<ChannelMessageAudit, EfCoreChannelMessageAuditRepository>();
            options.AddRepository<ChannelMessageStatsDaily, EfCoreChannelMessageStatsDailyRepository>();
            options.AddRepository<TelegramConnection, EfCoreTelegramConnectionRepository>();
            options.AddRepository<TelegramConnectionRateLimit, EfCoreTelegramConnectionRateLimitRepository>();
        });

        Configure<AbpDbConnectionOptions>(options =>
        {
            options.Databases.Configure(SufiComDbProperties.ConnectionStringName, db =>
            {
                db.IsUsedByTenants = true;
            });
        });
    }
}
