using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.Mellat;

[DependsOn(typeof(SufiFinancePaymentsDomainModule))]
public class SufiFinanceShaparakMellatProviderModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClient(MellatPaymentProviderOptions.HttpClientName);
        context.Services.AddTransient<ISufiPaymentProvider, ShaparakMellatPaymentProvider>();
        Configure<MellatPaymentProviderOptions>(_ => { });
        Configure<SufiPaymentProviderOptions>(options => options.Add(new ProviderDescriptor(
            ShaparakMellatPaymentProvider.ProviderKey, "Mellat", ["IRR", "IRT"],
            [
                new(ShaparakMellatPaymentProvider.TerminalIdParameter, "Terminal ID", GatewayParameterType.Text),
                new(ShaparakMellatPaymentProvider.UserNameParameter, "User name", GatewayParameterType.Text),
                new(ShaparakMellatPaymentProvider.UserPasswordParameter, "Password", GatewayParameterType.Secret, IsSecret: true),
                new(ShaparakMellatPaymentProvider.PayerIdParameter, "Payer ID", GatewayParameterType.Text, IsRequired: false),
                new(ShaparakMellatPaymentProvider.AdditionalDataParameter, "Additional data", GatewayParameterType.Text, IsRequired: false)
            ], supportsRefund: true)));
    }
}
