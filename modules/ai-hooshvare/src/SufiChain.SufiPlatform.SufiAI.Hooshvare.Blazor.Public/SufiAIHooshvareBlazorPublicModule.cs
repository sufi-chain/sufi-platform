using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Editors;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Launchers;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Services;
using SufiChain.SufiBlazor;
using SufiChain.SufiBlazor.Contracts.Editors;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public;

[DependsOn(
    typeof(SufiComChatBlazorPublicModule),
    typeof(SufiAIHooshvareApplicationContractsModule),
    typeof(SufiAIApplicationContractsModule))]
public class SufiAIHooshvareBlazorPublicModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddScoped<BrowserSessionStorageService>();
        context.Services.AddScoped<GlobalAiLauncherState>();
        context.Services.AddScoped<IAiLauncherSuppression, GlobalAiLauncherGate>();
        context.Services.AddScoped<ISbEditorAiAssistant, HooshvareSbEditorAiBridge>();
        context.Services.AddEditorToolbarContributor<HooshvareEditorToolbarContributor>();
    }
}
