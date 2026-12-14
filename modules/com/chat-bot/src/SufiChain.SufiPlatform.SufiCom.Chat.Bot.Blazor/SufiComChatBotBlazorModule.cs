using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor.Menus;
using SufiChain.SufiPlatform.UI.Navigation;
using SufiChain.SufiPlatform.UI.Routing;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor;

[DependsOn(
    typeof(SufiComChatBotApplicationContractsModule),
    typeof(SufiComChatBlazorPublicModule)
)]
public class SufiComChatBotBlazorModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<SufiRouterOptions>(options =>
        {
            options.AdditionalAssemblies.Add(typeof(SufiComChatBotBlazorModule).Assembly);
        });

        Configure<SufiNavigationOptions>(options =>
        {
            options.MenuContributors.Add(new ChatBotMenuContributor());
        });
    }
}
