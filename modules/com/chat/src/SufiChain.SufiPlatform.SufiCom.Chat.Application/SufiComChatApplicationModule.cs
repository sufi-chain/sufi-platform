using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;
using SufiChain.SufiPlatform.SufiCom.Chat.Configuration;
using SufiChain.SufiPlatform.SufiCom.Chat.Contacts;
using SufiChain.SufiPlatform.SufiCom.Chat.Integration;
using SufiChain.SufiPlatform.SufiCom.Chat.Mapping;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare;
using SufiChain.SufiPlatform.Ddd;
using SufiChain.SufiPlatform.FileManager.Configuration;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.Settings;
using SufiChain.SufiPlatform.Localization;
using Volo.Abp;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Modularity;
using SufiChain.SufiPlatform.SufiCom.Channels;

using Volo.Abp.DistributedLocking;
using Volo.Abp.Mapperly;
namespace SufiChain.SufiPlatform.SufiCom.Chat;

[DependsOn(
    typeof(SufiComChannelsModule),
    typeof(SufiComChatDomainModule),
    typeof(SufiComChatApplicationContractsModule),
    typeof(SufiAIHooshvareApplicationContractsModule),
    typeof(SufiAIHooshvareApplicationModule),
    typeof(SufiAIAbstractionsModule),
    typeof(SufiDddApplicationModule),
    typeof(SufiIdentityDomainModule),
    typeof(SufiIdentityApplicationContractsModule),
    typeof(AbpDistributedLockingAbstractionsModule),
    typeof(SufiChain.SufiPlatform.EventBus.SufiEventBusAbstractionsModule),
    typeof(AbpMapperlyModule),
    typeof(SufiSettingsDomainModule),
    typeof(SufiLocalizationApplicationContractsModule)
)]
public class SufiComChatApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();

        Configure<ChatOptions>(configuration.GetSection("Chat"));

        Configure<FileManagerOptions>(options => new ChatOptions().AddDefaultFileStructure(options));

        context.Services.Replace(ServiceDescriptor.Transient<IChatContactProvider, IdentityChatContactProvider>());
        context.Services.Replace(ServiceDescriptor.Transient<IChatAiWorkspaceProvider, SufiAIChatWorkspaceProvider>());
        context.Services.Replace(ServiceDescriptor.Transient<IChatAssistantWorkspaceResolver, SufiAIChatAssistantWorkspaceResolver>());

        context.Services.AddTransient<IChatIntegrationService, ChatIntegrationService>();
        context.Services.AddTransient<IChatBotChannelBridge, ChatBotChannelBridge>();
        context.Services.AddTransient<IChatBotAiCompletionSource, ChatBotAiCompletionSource>();

        context.Services.AddMapperlyObjectMapper<SufiComChatApplicationModule>();
        context.Services.AddTransient<ChatApplicationMapper>();
    }

    public override async Task OnApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        await context.AddBackgroundWorkerAsync<EmptyAssistantSessionSweepWorker>();
    }
}
