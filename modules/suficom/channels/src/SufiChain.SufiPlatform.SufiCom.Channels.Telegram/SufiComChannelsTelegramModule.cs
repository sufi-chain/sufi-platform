using SufiChain.SufiPlatform.SufiCom.Channels;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCom.Channels.Telegram;

[DependsOn(typeof(SufiComChannelsModule))]
public class SufiComChannelsTelegramModule : AbpModule
{
}
