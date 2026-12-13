using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.AspNetCore.Mvc;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot;

[DependsOn(
    typeof(SufiComChatBotApplicationContractsModule),
    typeof(SufiAspNetCoreMvcModule)
)]
public class SufiComChatBotHttpApiModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        PreConfigure<AbpAspNetCoreMvcOptions>(options =>
        {
            options.ConventionalControllers.Create(typeof(SufiComChatBotApplicationContractsModule).Assembly, opts =>
            {
                opts.RootPath = "chat-bot";
                opts.RemoteServiceName = ChatBotRemoteServiceConsts.RemoteServiceName;
                opts.TypePredicate = type =>
                    type != typeof(IBotConversationOrchestrator) &&
                    type != typeof(IBotChannelUpdateHandler) &&
                    type != typeof(IChatBotAiReplyService);
            });
        });
    }
}
