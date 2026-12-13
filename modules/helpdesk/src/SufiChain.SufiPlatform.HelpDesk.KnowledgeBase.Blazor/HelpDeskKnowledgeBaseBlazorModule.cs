using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.FileManager.Blazor;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Blazor.Menus;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Blazor.Projects;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Editors;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Toolbars;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.Menus.Blazor;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Editors;
using SufiChain.SufiPlatform.UI.Navigation;
using SufiChain.SufiPlatform.UI.Routing;
using SufiChain.SufiBlazor;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;

[DependsOn(
    typeof(HelpDeskKnowledgeBaseApplicationContractsModule),
    typeof(SufiMenusBlazorModule),
    typeof(SufiFileManagerBlazorModule),
    typeof(SufiAIHooshvareBlazorPublicModule))]
public class HelpDeskKnowledgeBaseBlazorModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddTransient<IProjectSettingsTabContributor, KnowledgeBaseProjectSettingsTabContributor>();
        context.Services.AddScoped<ArticleEditorToolbarActionService>();
        context.Services.AddScoped<IHooshvareEditorAssistant, KnowledgeBaseHooshvareEditorAssistant>();
        context.Services.AddEditorToolbarContributor<ArticleEditorToolbarContributor>();

        Configure<SufiNavigationOptions>(options =>
        {
            options.MenuContributors.Add(new KnowledgeBaseMenuContributor());
        });

        Configure<SufiRouterOptions>(options =>
        {
            options.AdditionalAssemblies.Add(typeof(HelpDeskKnowledgeBaseBlazorModule).Assembly);
        });
    }
}
