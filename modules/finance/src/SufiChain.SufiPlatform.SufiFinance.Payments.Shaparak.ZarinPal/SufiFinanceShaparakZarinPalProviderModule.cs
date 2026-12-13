using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.ZarinPal;

[DependsOn(typeof(SufiFinancePaymentsDomainModule))]
public class SufiFinanceShaparakZarinPalProviderModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        ZarinPalHttpClientSetup.Add(context.Services);
        context.Services.AddTransient<ISufiPaymentProvider, ShaparakZarinPalPaymentProvider>();

        Configure<ZarinPalPaymentProviderOptions>(_ => { });
        Configure<SufiPaymentProviderOptions>(options =>
        {
            options.Add(new ProviderDescriptor(
                ShaparakZarinPalPaymentProvider.ProviderKey,
                "ZarinPal",
                ["IRR", "IRT"],
                [
                    new ProviderParameterDescriptor(
                        ShaparakZarinPalPaymentProvider.MerchantIdParameter,
                        "Merchant ID",
                        GatewayParameterType.Text),
                    new ProviderParameterDescriptor(
                        ShaparakZarinPalPaymentProvider.AuthorizationTokenParameter,
                        "Refund authorization token",
                        GatewayParameterType.Secret,
                        IsRequired: false,
                        IsSecret: true),
                    new ProviderParameterDescriptor(
                        ShaparakZarinPalPaymentProvider.DescriptionParameter,
                        "Payment description",
                        GatewayParameterType.Text,
                        IsRequired: false),
                    new ProviderParameterDescriptor(
                        ShaparakZarinPalPaymentProvider.MobileParameter,
                        "Payer mobile",
                        GatewayParameterType.Text,
                        IsRequired: false),
                    new ProviderParameterDescriptor(
                        ShaparakZarinPalPaymentProvider.EmailParameter,
                        "Payer email",
                        GatewayParameterType.Text,
                        IsRequired: false),
                    new ProviderParameterDescriptor(
                        ShaparakZarinPalPaymentProvider.TerminalIdParameter,
                        "Terminal ID",
                        GatewayParameterType.Text,
                        IsRequired: false)
                ],
                supportsRefund: true));
        });
    }
}
