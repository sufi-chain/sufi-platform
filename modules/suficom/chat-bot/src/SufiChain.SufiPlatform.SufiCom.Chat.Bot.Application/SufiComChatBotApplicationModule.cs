using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.Ddd;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;
using Volo.Abp.Modularity;
using Volo.Abp.Security;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot;

[DependsOn(
    typeof(SufiComChatBotDomainModule),
    typeof(SufiComChatBotApplicationContractsModule),
    typeof(SufiDddApplicationModule),
    typeof(AbpSecurityModule)
)]
public class SufiComChatBotApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddTransient<IBotChannelResolver, BotChannelResolver>();
        context.Services.AddTransient<IChatBotAiReplyService, ChatBotAiReplyService>();
    }
}
