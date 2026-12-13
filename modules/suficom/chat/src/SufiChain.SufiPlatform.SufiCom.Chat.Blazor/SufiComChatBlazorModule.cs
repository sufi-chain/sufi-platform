using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiCom.Chat;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Menus;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public;
using SufiChain.SufiPlatform.FileManager.Blazor;
using SufiChain.SufiPlatform.Settings.Blazor;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Settings;
using SufiChain.SufiPlatform.UI.Navigation;
using SufiChain.SufiPlatform.UI.Routing;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor;

[DependsOn(
    typeof(SufiComChatApplicationContractsModule),
    typeof(SufiComChatBlazorPublicModule),
    typeof(SufiFileManagerBlazorModule),
    typeof(SufiSettingsBlazorModule)
)]
public class SufiComChatBlazorModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<SufiRouterOptions>(options =>
        {
            options.AdditionalAssemblies.Add(typeof(SufiComChatBlazorModule).Assembly);
        });

        Configure<SufiNavigationOptions>(options =>
        {
            options.MenuContributors.Add(new ChatMenuContributor());
        });

        Configure<SettingsComponentOptions>(options =>
        {
            options.Contributors.Add(new ChatSettingsGroupContributor());
            options.Contributors.Add(new ChatTimeoutSettingsGroupContributor());
        });
    }
}
