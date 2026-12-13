using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiCom.Outbound;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.PayPal;

[DependsOn(typeof(SufiFinancePaymentsDomainModule))]
public class SufiFinancePayPalProviderModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        context.Services.AddTransient<PayPalForeignHostRelayHandler>();
        context.Services.AddHttpClient(PayPalPaymentProviderOptions.HttpClientName, client =>
            {
                client.Timeout = ForeignHostHttpTimeout.Resolve(configuration[ForeignHostHttpTimeout.ConfigurationKey]);
            })
            .AddHttpMessageHandler<PayPalForeignHostRelayHandler>();
        context.Services.AddTransient<ISufiPaymentProvider, PayPalPaymentProvider>();
        context.Services.AddTransient<ISufiPaymentWebhookProvider, PayPalPaymentProvider>();
        Configure<PayPalPaymentProviderOptions>(_ => { });
        Configure<SufiPaymentProviderOptions>(options => options.Add(new ProviderDescriptor(
            PayPalPaymentProvider.ProviderKey,
            "PayPal",
            ["USD", "EUR", "GBP", "CAD", "AUD", "JPY"],
            [
                new(PayPalPaymentProvider.ClientIdParameter, "Client ID", GatewayParameterType.Text),
                new(PayPalPaymentProvider.ClientSecretParameter, "Client secret", GatewayParameterType.Secret, IsSecret: true),
                new(PayPalPaymentProvider.WebhookIdParameter, "Webhook ID", GatewayParameterType.Text)
            ],
            icon: "paypal",
            supportsRefund: true)));
    }
}
