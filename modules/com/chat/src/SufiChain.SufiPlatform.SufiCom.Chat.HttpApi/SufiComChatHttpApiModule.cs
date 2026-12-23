using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;
using SufiChain.SufiPlatform.SufiCom.Chat.Contacts;
using SufiChain.SufiPlatform.SufiCom.Chat.ConversationLinks;
using SufiChain.SufiPlatform.SufiCom.Chat.Integration;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Channels;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using SufiChain.SufiPlatform.SufiCom.Chat.Settings;
using SufiChain.SufiPlatform.SufiCom.Chat.Transcripts;
using SufiChain.SufiPlatform.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.SignalR;
using Volo.Abp.Modularity;
using Microsoft.AspNetCore.SignalR;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;

namespace SufiChain.SufiPlatform.SufiCom.Chat;

[DependsOn(
    typeof(SufiComChatApplicationContractsModule),
    typeof(SufiAspNetCoreMvcModule),
    typeof(AbpAspNetCoreSignalRModule)
)]
public class SufiComChatHttpApiModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        PreConfigure<AbpAspNetCoreMvcOptions>(options =>
        {
            options.ConventionalControllers
                .Create(typeof(SufiComChatApplicationContractsModule).Assembly, opts =>
                {
                    opts.RootPath = "chat";
                    opts.RemoteServiceName = ChatRemoteServiceConsts.RemoteServiceName;
                    opts.TypePredicate = type =>
                        type != typeof(IChatAiUsageAppService) &&
                        type != typeof(IChatAssistantAvailabilityAppService) &&
                        type != typeof(IChatAssistantWorkspaceResolver) &&
                        type != typeof(IChatContactAppService) &&
                        type != typeof(IConversationLinkAppService) &&
                        type != typeof(IChatMessageAppService) &&
                        type != typeof(IChatSessionAppService) &&
                       type != typeof(IChatIntegrationService) &&
                        type != typeof(ITelegramBridgeIntegrationService) &&
                       type != typeof(IChatTranscriptExporter) &&
                        type != typeof(IChatSettingsAppService) &&
                        type != typeof(IChatComposerCapabilitiesAppService) &&
                        type != typeof(IChatComposerUploadAppService) &&
                        type != typeof(IChatOperatorHooshvareAppService) &&
                        type != typeof(IChannelInboundMessageAppService) &&
                        type != typeof(IEmptyAssistantSessionAppService);
                });
        });
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services
            .AddSignalR()
            .AddHubOptions<Realtime.ChatHub>(options =>
            {
                // Map Context.User (or a validated hub ticket) into ABP's ambient principal so
                // ICurrentUser/IPermissionChecker resolve correctly inside ChatHub methods.
                options.AddFilter<ChatHubCurrentPrincipalFilter>();
                options.AddFilter<ChatHubClientExceptionFilter>();
            });

        // Default no-op ticket protector. Hosting integrations (e.g. Blazor Server) replace it.
        context.Services.TryAddTransient<IChatHubTicketProtector, NullChatHubTicketProtector>();
    }
}
