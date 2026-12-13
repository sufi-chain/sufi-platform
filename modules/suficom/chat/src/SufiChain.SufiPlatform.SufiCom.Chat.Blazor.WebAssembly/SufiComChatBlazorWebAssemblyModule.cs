using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.WebAssembly.Services;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.WebAssembly;

[DependsOn(typeof(SufiComChatBlazorModule))]
public class SufiComChatBlazorWebAssemblyModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.RemoveAll<IChatHubConnectionAccessTokenProvider>();
        context.Services.AddScoped<IChatHubConnectionAccessTokenProvider, WebAssemblyChatHubConnectionAccessTokenProvider>();
    }
}
