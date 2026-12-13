using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SufiChain.SufiPlatform.SufiCom.Blazor.Server.Services;
using SufiChain.SufiPlatform.SufiCom.Blazor.Services;
using SufiChain.SufiPlatform.SufiCom.Blazor.Toolbars;
using SufiChain.SufiPlatform.SufiCom.Inbox;
using SufiChain.SufiPlatform.UI.Toolbars;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCom;

[DependsOn(
    typeof(SufiComBlazorModule)
)]
public class SufiComBlazorServerModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Replace(ServiceDescriptor.Scoped<IInboxHubConnectionAccessTokenProvider, ServerInboxHubConnectionAccessTokenProvider>());
        context.Services.Replace(ServiceDescriptor.Singleton<IInboxHubTicketProtector, DataProtectionInboxHubTicketProtector>());

        Configure<ToolbarOptions>(options =>
        {
            options.Contributors.Add(new InboxToolbarContributor());
        });
    }
}
