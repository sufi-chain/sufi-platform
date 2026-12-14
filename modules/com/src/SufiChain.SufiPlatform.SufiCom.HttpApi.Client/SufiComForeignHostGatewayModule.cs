using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SufiChain.SufiPlatform.SufiCom.Connections;
using SufiChain.SufiPlatform.SufiCom.Outbound;
using Volo.Abp.Http.Client;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCom;

/// <summary>
/// Iran-side relay for the user-account Telegram channel. When <c>ForeignHost:Enabled</c> is
/// true and a base URL is set, this module replaces <c>FakeTelegramForeignGateway</c> with an
/// HttpApi.Client proxy. Any other configuration keeps the in-process gateway. Client apps
/// must not depend on this module: they would have to hold the shared HMAC key.
/// </summary>
[DependsOn(
    typeof(SufiComApplicationContractsModule),
    typeof(SufiComHmacModule),
    typeof(SufiComForeignHostContractsModule),
    typeof(AbpHttpClientModule))]
public class SufiComForeignHostGatewayModule : AbpModule
{
    public const string RemoteServiceName = "ForeignHost";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        var input = new ForeignHostOutboundInput
        {
            Enabled = configuration["ForeignHost:Enabled"],
            BaseUrl = configuration["ForeignHost:BaseUrl"],
            PaymentsBaseUrl = configuration["ForeignHost:Payments:BaseUrl"],
            BotRelayBaseUrl = configuration["TelegramBot:RelayBaseUrl"],
            SharedKey = configuration["ForeignHost:Hmac:SharedKey"]
        };
        ForeignHostOutboundSelector.ValidateTelegramRelay(input);

        context.Services.AddSingleton<ITelegramHmacKeyProvider, ConfigurationTelegramHmacKeyProvider>();
        context.Services.AddTransient<TelegramHmacSigningHandler>();

        var decision = ForeignHostOutboundSelector.Decide(input);
        if (!decision.TelegramRelay || string.IsNullOrWhiteSpace(decision.TelegramBaseUrl))
        {
            return;
        }

        Configure<AbpRemoteServiceOptions>(options =>
        {
            options.RemoteServices[RemoteServiceName] = new RemoteServiceConfiguration(
                decision.TelegramBaseUrl.TrimEnd('/') + "/");
        });

        PreConfigure<AbpHttpClientBuilderOptions>(options =>
        {
            options.ProxyClientBuildActions.Add((remoteServiceName, clientBuilder) =>
            {
                if (!string.Equals(remoteServiceName, RemoteServiceName, StringComparison.Ordinal))
                {
                    return;
                }

                clientBuilder.AddHttpMessageHandler<TelegramHmacSigningHandler>();
                clientBuilder.ConfigureHttpClient(client =>
                {
                    client.Timeout = ForeignHostHttpTimeout.Resolve(
                        configuration[ForeignHostHttpTimeout.ConfigurationKey]);
                });
            });
        });

        context.Services.AddHttpClientProxy<IForeignHostTelegramAppService>(RemoteServiceName);
    }

    public override void PostConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        var decision = ForeignHostOutboundSelector.Decide(new ForeignHostOutboundInput
        {
            Enabled = configuration["ForeignHost:Enabled"],
            BaseUrl = configuration["ForeignHost:BaseUrl"],
            PaymentsBaseUrl = configuration["ForeignHost:Payments:BaseUrl"],
            BotRelayBaseUrl = configuration["TelegramBot:RelayBaseUrl"],
            SharedKey = configuration["ForeignHost:Hmac:SharedKey"]
        });
        if (!decision.TelegramRelay)
        {
            return;
        }

        context.Services.Replace(ServiceDescriptor.Transient<ITelegramForeignGateway, HttpTelegramForeignGateway>());
    }
}
