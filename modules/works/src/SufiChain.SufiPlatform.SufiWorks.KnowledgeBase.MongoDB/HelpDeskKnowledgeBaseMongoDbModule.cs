using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.MongoDB;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.Core;
using SufiChain.SufiPlatform.Menus.MongoDB;
using Volo.Abp.Data;
using Volo.Abp.Modularity;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;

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