using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor.Menus;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor.Projects;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public;
using SufiChain.SufiPlatform.UI.Navigation;
using SufiChain.SufiPlatform.UI.Routing;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor;

[DependsOn(
    typeof(HelpDeskLiveChatApplicationContractsModule),
    typeof(SufiComChatBlazorPublicModule)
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
