using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.MongoDB;
using Volo.Abp.Data;
using Volo.Abp.Modularity;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat;

[DependsOn(
    typeof(HelpDeskLiveChatDomainModule),
    typeof(HelpDeskMongoDbModule),
    typeof(AbpMongoDbModule)
)]
public class HelpDeskLiveChatMongoDbModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddMongoDbContext<LiveChatMongoDbContext>(options =>
        {
            options.AddDefaultRepositories(includeAllEntities: true);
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
