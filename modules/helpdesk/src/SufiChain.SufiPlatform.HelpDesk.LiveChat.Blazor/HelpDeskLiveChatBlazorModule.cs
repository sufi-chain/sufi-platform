using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor.Menus;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor.Projects;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public;
using SufiChain.SufiPlatform.UI.Navigation;
using SufiChain.SufiPlatform.UI.Routing;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor;

[DependsOn(
    typeof(HelpDeskLiveChatApplicationContractsModule),
    typeof(SufiComChatBlazorPublicModule),
    typeof(SufiAIHooshvareBlazorPublicModule)
)]
public class HelpDeskLiveChatBlazorModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddTransient<IProjectSettingsTabContributor, LiveChatProjectSettingsTabContributor>();

        Configure<SufiRouterOptions>(options =>
        {
            options.AdditionalAssemblies.Add(typeof(HelpDeskLiveChatBlazorModule).Assembly);
        });

        Configure<SufiNavigationOptions>(options =>
        {
            options.MenuContributors.Add(new LiveChatMenuContributor());
        });
    }
}
