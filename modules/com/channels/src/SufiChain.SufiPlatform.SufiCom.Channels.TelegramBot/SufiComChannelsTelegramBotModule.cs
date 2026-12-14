using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Channels;
using SufiChain.SufiPlatform.SufiCom.Outbound;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCom.Channels.TelegramBot;

/// <summary>
/// Optional Bot API connector. A web-only host omits this module and does not reference this assembly.
/// Chat Bot domain and application projects do not reference it.
/// </summary>
[DependsOn(typeof(SufiComChannelsModule), typeof(SufiComHmacModule))]
public class SufiComChannelsTelegramBotModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        context.Services.Configure<TelegramBotOptions>(configuration.GetSection(TelegramBotOptions.SectionName));
        context.Services.AddHttpClient(TelegramBotOptions.HttpClientName, client =>
        {
            client.Timeout = ForeignHostHttpTimeout.Resolve(configuration[ForeignHostHttpTimeout.ConfigurationKey]);
        });
    }
}
