using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Editors;
using SufiChain.SufiPlatform.Settings.Blazor;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.SufiCom.Blazor.Editors;
using SufiChain.SufiPlatform.SufiCom.Blazor.Settings;
using SufiChain.SufiPlatform.SufiCom.Blazor.Menus;
using SufiChain.SufiPlatform.SufiCom.Blazor.Public;
using SufiChain.SufiPlatform.SufiCom.Blazor.Services;
using SufiChain.SufiPlatform.SufiCom.Blazor.Toolbars;
using SufiChain.SufiPlatform.FileManager.Blazor.Public;
using SufiChain.SufiPlatform.Users.Blazor.Public;
using SufiChain.SufiPlatform.UI.Navigation;
using SufiChain.SufiPlatform.UI.Routing;
using SufiChain.SufiBlazor;
using Volo.Abp.Modularity;

using Volo.Abp.Mapperly;
namespace SufiChain.SufiPlatform.SufiCom;

[DependsOn(
    typeof(SufiComBlazorPublicModule),
    typeof(SufiAIHooshvareBlazorPublicModule),
    typeof(SufiFileManagerBlazorPublicModule),
    typeof(SufiUsersBlazorPublicModule),
    typeof(SufiSettingsBlazorModule),
    typeof(AbpMapperlyModule)
)]
public class SufiComBlazorModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddMapperlyObjectMapper<SufiComBlazorModule>();
        context.Services.AddScoped<MarkEditorToolbarActionService>();
        context.Services.AddScoped<IHooshvareEditorAssistant, TemplateHooshvareEditorAssistant>();
        context.Services.TryAddScoped<IInboxHubConnectionAccessTokenProvider, NullInboxHubConnectionAccessTokenProvider>();
        context.Services.AddEditorToolbarContributor<TemplateEditorToolbarContributor>();

        Configure<SufiNavigationOptions>(options =>
        {
            options.MenuContributors.Add(new SufiComMenuContributor());
        });

        Configure<SufiRouterOptions>(options =>
        {
            options.AdditionalAssemblies.Add(typeof(SufiComBlazorModule).Assembly);
        });

        Configure<SettingsComponentOptions>(options =>
        {
            options.Contributors.Add(new CommunicationsSettingsGroupContributor());
        });
    }
}
