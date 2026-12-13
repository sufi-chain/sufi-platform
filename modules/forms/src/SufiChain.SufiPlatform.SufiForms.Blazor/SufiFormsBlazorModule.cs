using SufiChain.SufiPlatform.FileManager.Blazor;
using SufiChain.SufiPlatform.Settings.Blazor;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.SufiForms.Blazor.Settings;
using SufiChain.SufiPlatform.Identity.Blazor.Public;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public;
using SufiChain.SufiPlatform.SufiForms;
using SufiChain.SufiPlatform.SufiForms.Blazor.Menus;
using SufiChain.SufiPlatform.Tags.Blazor;
using SufiChain.SufiPlatform.UI.Navigation;
using SufiChain.SufiPlatform.UI.Routing;
using SufiChain.SufiPlatform.Users.Blazor.Public;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiForms.Blazor;

[DependsOn(
    typeof(SufiFormsApplicationContractsModule),
    typeof(SufiTagsBlazorModule),
    typeof(SufiFileManagerBlazorModule),
    typeof(SufiUsersBlazorPublicModule),
    typeof(SufiIdentityBlazorPublicModule),
    typeof(SufiAIHooshvareBlazorPublicModule),
    typeof(SufiSettingsBlazorModule))]
public class SufiFormsBlazorModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<SufiRouterOptions>(options =>
            options.AdditionalAssemblies.Add(typeof(SufiFormsBlazorModule).Assembly));

        Configure<SufiNavigationOptions>(options =>
            options.MenuContributors.Add(new FormsMenuContributor()));

        Configure<SettingsComponentOptions>(options =>
            options.Contributors.Add(new FormsSettingsGroupContributor()));
    }
}
