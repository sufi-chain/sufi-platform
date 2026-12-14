using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiCom.Outbound;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCom;

public class SufiComHmacModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<IForeignHostOutboundTransport, ConfigurationForeignHostOutboundTransport>();
    }
}

/// <summary>
/// Marker for relay contracts that live in this open-source assembly.
/// A commercial edge host can still call the same HTTP surface.
/// </summary>
public class SufiComForeignHostContractsModule : AbpModule
{
}

internal class ConfigurationForeignHostOutboundTransport : IForeignHostOutboundTransport
{
    private readonly IConfiguration _configuration;

    public ConfigurationForeignHostOutboundTransport(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public ForeignHostOutboundDecision Current => ForeignHostOutboundSelector.Decide(new ForeignHostOutboundInput
    {
        Enabled = _configuration["ForeignHost:Enabled"],
        BaseUrl = _configuration["ForeignHost:BaseUrl"],
        PaymentsBaseUrl = _configuration["ForeignHost:Payments:BaseUrl"],
        BotRelayBaseUrl = _configuration["TelegramBot:RelayBaseUrl"],
        SharedKey = _configuration["ForeignHost:Hmac:SharedKey"]
    });
}
