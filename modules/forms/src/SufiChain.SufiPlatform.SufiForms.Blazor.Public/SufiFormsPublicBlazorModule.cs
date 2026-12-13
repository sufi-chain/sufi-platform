using SufiChain.SufiPlatform.Identity.Blazor.Public;
using SufiChain.SufiPlatform.SufiForms;
using SufiChain.SufiPlatform.Tags.Blazor;
using SufiChain.SufiPlatform.UI.Routing;
using SufiChain.SufiPlatform.Users.Blazor.Public;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiForms.Blazor.Public;

[DependsOn(
    typeof(SufiFormsApplicationContractsModule),
    typeof(SufiTagsBlazorModule),
    typeof(SufiUsersBlazorPublicModule),
    typeof(SufiIdentityBlazorPublicModule))]
public class SufiFormsPublicBlazorModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<SufiRouterOptions>(options =>
            options.AdditionalAssemblies.Add(typeof(SufiFormsPublicBlazorModule).Assembly));
    }
}
