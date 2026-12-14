using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Localization;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Localization;
using SufiChain.SufiPlatform.FileManager.Blazor.Public;
using Volo.Abp.Localization;
using Volo.Abp.Modularity;
using Volo.Abp.VirtualFileSystem;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public;

[DependsOn(
    typeof(SufiComChatApplicationContractsModule),
    typeof(SufiFileManagerBlazorPublicModule))]
public class SufiComChatBlazorPublicModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Configure<ChatBlazorPublicOptions>(
            context.Services.GetConfiguration().GetSection("ChatBlazorPublic"));
        context.Services.AddScoped<ChatMessengerState>();
        context.Services.AddScoped<ChatComposerJsInterop>();
        context.Services.AddScoped<ChatMessageTimelineJsInterop>();
        context.Services.AddScoped<IChatHubClientService, ChatHubClientService>();
        // TryAdd so hosting integrations (Blazor Server) can Replace with a real token provider
        // without a later AddScoped(Null...) winning as last-registration.
        context.Services.TryAddScoped<IChatHubConnectionAccessTokenProvider, NullChatHubConnectionAccessTokenProvider>();

        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<SufiComChatBlazorPublicModule>();
        });

        Configure<AbpLocalizationOptions>(options =>
        {
            options.Resources
                .Add<ChatPublicResource>("en")
                .AddBaseTypes(typeof(ChatResource))
                .AddVirtualJson("/Localization/ChatPublic");
        });
    }
}
