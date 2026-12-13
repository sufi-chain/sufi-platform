using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Services;
using SufiChain.SufiPlatform.SufiCom.Chat;
using SufiChain.SufiPlatform.HelpDesk;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.Menus;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Search;
using SufiChain.SufiPlatform.SufiAI.Hooshvare;
using SufiChain.SufiPlatform.Tags;
using SufiChain.SufiPlatform.Localization;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;

[DependsOn(
    typeof(HelpDeskKnowledgeBaseDomainModule),
    typeof(HelpDeskApplicationModule),
    typeof(HelpDeskKnowledgeBaseApplicationContractsModule),
    typeof(SufiComChatApplicationModule),
    typeof(SufiAIHooshvareApplicationContractsModule),
    typeof(SufiAIHooshvareApplicationModule),
    typeof(SufiMenusApplicationModule),
    typeof(SufiTagsApplicationModule),
    typeof(SufiTagsAbstractionsModule),
    typeof(SufiFileManagerApplicationModule),
    typeof(SufiLocalizationApplicationContractsModule)
)]
public class HelpDeskKnowledgeBaseApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<KBSearchOptions>(options =>
        {
            options.Provider = KBSearchProvider.InMemoryRedisCache;
        });

        context.Services.Replace(ServiceDescriptor.Transient<IKnowledgeBasePublicationGuard, KnowledgeBasePublicationGuard>());
    }
}
