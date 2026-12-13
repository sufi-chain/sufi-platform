using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiBlazor;
using SufiChain.SufiPlatform.Content.Rendering;
using SufiChain.SufiPlatform.SufiCMS;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Editors;
using SufiChain.SufiPlatform.FileManager.Blazor;
using SufiChain.SufiPlatform.Settings.Blazor;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Settings;
using SufiChain.SufiPlatform.SufiCMS.Menus;
using SufiChain.SufiPlatform.SufiCMS.Public.Blazor;
using SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Layouts;
using SufiChain.SufiPlatform.UI.Navigation;
using SufiChain.SufiPlatform.UI.Routing;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor;

/// <summary>
/// Admin CMS UI. Public pages stay on <c>SufiCMSPublicBlazorModule</c>, which a host
/// depends on only when it serves the public site. That keeps <c>@page "/"</c> off the panel router.
/// PanelHosts still register the headless public layout and the public rendering services so
/// <c>/panel/cms/preview</c> can render a draft without DualSidebar chrome inside the editor iframe.
/// </summary>
[DependsOn(
    typeof(SufiCMSApplicationContractsModule),
    typeof(ContentRenderingModule),
    typeof(SufiFileManagerBlazorModule),
    typeof(SufiAIHooshvareBlazorPublicModule),
    typeof(SufiSettingsBlazorModule))]
public class SufiCMSBlazorModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<SufiRouterOptions>(options =>
            options.AdditionalAssemblies.Add(typeof(SufiCMSBlazorModule).Assembly));

        Configure<SufiNavigationOptions>(options =>
            options.MenuContributors.Add(new CMSMenuContributor()));

        Configure<SettingsComponentOptions>(options =>
            options.Contributors.Add(new CmsSettingsGroupContributor()));

        // Safe when PublicBlazorModule also sets this (same type). Needed on PanelHost alone.
        CMSLayouts.Public = typeof(CmsPublicLayout);
        // Same services the public module registers. TryAdd keeps a host that loads both modules to one copy.
        CmsPublicPreviewServices.Add(context.Services);
        context.Services.AddScoped<CmsPostImageInsertService>();
        context.Services.AddEditorToolbarContributor<CmsPostImageToolbarContributor>();
    }
}
