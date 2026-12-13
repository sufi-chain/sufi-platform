using SufiChain.SufiPlatform.AspNetCore.Mvc;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCom.Channels.TelegramBot;

[DependsOn(
    typeof(SufiComChannelsTelegramBotModule),
    typeof(SufiComChatBotApplicationContractsModule),
    typeof(SufiAspNetCoreMvcModule))]
public class SufiComChannelsTelegramBotHttpApiModule : AbpModule
{
}
