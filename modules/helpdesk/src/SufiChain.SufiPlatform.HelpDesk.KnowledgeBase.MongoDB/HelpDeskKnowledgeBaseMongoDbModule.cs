using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.HelpDesk;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.MongoDB;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.Core;
using SufiChain.SufiPlatform.Menus.MongoDB;
using Volo.Abp.Data;
using Volo.Abp.Modularity;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;

[DependsOn(
    typeof(HelpDeskKnowledgeBaseDomainModule),
    typeof(HelpDeskMongoDbModule),
    typeof(AbpMongoDbModule),
    typeof(SufiMenusMongoDbModule)
)]
public class HelpDeskKnowledgeBaseMongoDbModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddMongoDbContext<KnowledgeBaseMongoDbContext>(options =>
        {
            options.AddDefaultRepositories();
            options.AddRepository<KBArticle, MongoKBArticleRepository>();
            options.AddRepository<KBArticleVersion, MongoKBArticleVersionRepository>();
        });

        Configure<AbpDbConnectionOptions>(options =>
        {
            options.Databases.Configure(HelpDeskKnowledgeBaseDbProperties.ConnectionStringName, db =>
            {
                db.IsUsedByTenants = true;
            });
        });
    }
}