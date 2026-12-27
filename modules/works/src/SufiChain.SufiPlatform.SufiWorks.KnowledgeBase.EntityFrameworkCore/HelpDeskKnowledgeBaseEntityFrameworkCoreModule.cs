using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.Core;
using SufiChain.SufiPlatform.Menus.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;

[DependsOn(
    typeof(HelpDeskKnowledgeBaseDomainModule),
    typeof(HelpDeskEntityFrameworkCoreModule),
    typeof(AbpEntityFrameworkCoreModule),
    typeof(SufiMenusEntityFrameworkCoreModule)
)]
public class HelpDeskKnowledgeBaseEntityFrameworkCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<KnowledgeBaseDbContext>(options =>
        {
            options.AddDefaultRepositories<IKnowledgeBaseDbContext>(includeAllEntities: false);
            options.AddRepository<KBArticle, EfCoreKBArticleRepository>();
            options.AddRepository<KBArticleVersion, EfCoreKBArticleVersionRepository>();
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