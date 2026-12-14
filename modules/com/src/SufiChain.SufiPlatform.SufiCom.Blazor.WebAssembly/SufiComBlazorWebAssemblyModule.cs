using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SufiChain.SufiPlatform.SufiCom.Blazor.Services;
using SufiChain.SufiPlatform.SufiCom.Blazor.Toolbars;
using SufiChain.SufiPlatform.SufiCom.Blazor.WebAssembly.Services;
using SufiChain.SufiPlatform.UI.Toolbars;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCom;

[DependsOn(
    typeof(SufiComBlazorModule),
    typeof(SufiComHttpApiClientModule)
)]
public class SufiComBlazorWebAssemblyModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Replace(ServiceDescriptor.Scoped<IInboxHubConnectionAccessTokenProvider, WebAssemblyInboxHubConnectionAccessTokenProvider>());

        Configure<ToolbarOptions>(options =>
        {
            options.Contributors.Add(new InboxToolbarContributor());
        });
    }
}
