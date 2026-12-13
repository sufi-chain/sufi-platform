using SufiChain.SufiPlatform.Content.Rendering;
using SufiChain.SufiPlatform.Menus;
using SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Layouts;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public;
using SufiChain.SufiPlatform.SufiForms.Blazor.Public;
using SufiChain.SufiPlatform.UI.Routing;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor;

[DependsOn(
    typeof(SufiCMSApplicationContractsModule),
    typeof(SufiMenusApplicationContractsModule),
    typeof(SufiFormsPublicBlazorModule),
    typeof(SufiComChatBlazorPublicModule),
    typeof(ContentRenderingModule))]
public class SufiCMSPublicBlazorModule : AbpModule
{
    public SufiCMSPublicBlazorModule()
    {
        // CmsPublicPreviewServices.Add is the single registration path, shared with the admin module.
        SkipAutoServiceRegistration = true;
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<SufiRouterOptions>(options =>
            options.AdditionalAssemblies.Add(typeof(SufiCMSPublicBlazorModule).Assembly));

        CmsPublicPreviewServices.Add(context.Services);
        CMSLayouts.Public = typeof(CmsPublicLayout);
    }
}
