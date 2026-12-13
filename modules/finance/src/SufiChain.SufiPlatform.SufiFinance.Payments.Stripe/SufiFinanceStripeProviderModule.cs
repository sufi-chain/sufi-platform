using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiCom.Outbound;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Stripe;

[DependsOn(typeof(SufiFinancePaymentsDomainModule))]
public class SufiFinanceStripeProviderModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        context.Services.AddTransient<StripeForeignHostRelayHandler>();
        context.Services.AddHttpClient(StripePaymentProviderOptions.HttpClientName, client =>
            {
                client.Timeout = ForeignHostHttpTimeout.Resolve(configuration[ForeignHostHttpTimeout.ConfigurationKey]);
            })
            .AddHttpMessageHandler<StripeForeignHostRelayHandler>();
        context.Services.AddTransient<ISufiPaymentProvider, StripePaymentProvider>();
        context.Services.AddTransient<ISufiPaymentWebhookProvider, StripePaymentProvider>();
        Configure<StripePaymentProviderOptions>(_ => { });
        Configure<SufiPaymentProviderOptions>(options =>
        {
            options.Add(new ProviderDescriptor(
                StripePaymentProvider.ProviderKey,
                "Stripe",
                StripePaymentProvider.SupportedCurrencies,
                [
                    new(StripePaymentProvider.SecretKeyParameter, "Secret key", GatewayParameterType.Secret, IsSecret: true),
                    new(StripePaymentProvider.PublishableKeyParameter, "Publishable key", GatewayParameterType.Text),
                    new(StripePaymentProvider.WebhookSecretParameter, "Webhook signing secret", GatewayParameterType.Secret, IsSecret: true)
                ],
                icon: "credit-card",
                supportsRefund: true));
        });
    }
}
