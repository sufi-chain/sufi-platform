using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.EntityFrameworkCore.Repositories;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Presence;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Sessions;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat;

[DependsOn(
    typeof(HelpDeskLiveChatDomainModule),
    typeof(HelpDeskEntityFrameworkCoreModule),
    typeof(AbpEntityFrameworkCoreModule)
)]
public class HelpDeskLiveChatEntityFrameworkCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<LiveChatDbContext>(options =>
        {
            options.AddDefaultRepositories<ILiveChatDbContext>(includeAllEntities: true);

            options.AddRepository<LiveChatSessionProfile, EfCoreLiveChatSessionProfileRepository>();
            options.AddRepository<LiveChatHandoffAudit, EfCoreLiveChatHandoffAuditRepository>();
            options.AddRepository<LiveChatInboxConfig, EfCoreLiveChatInboxConfigRepository>();
            options.AddRepository<OperatorPresence, EfCoreOperatorPresenceRepository>();
        });

        Configure<AbpDbConnectionOptions>(options =>
        {
            options.Databases.Configure(HelpDeskLiveChatDbProperties.ConnectionStringName, db =>
            {
                db.IsUsedByTenants = true;
            });
        });
    }
}
