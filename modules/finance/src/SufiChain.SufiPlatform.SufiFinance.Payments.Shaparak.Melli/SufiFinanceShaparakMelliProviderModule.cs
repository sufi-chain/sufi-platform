using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;
namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.Melli;
[DependsOn(typeof(SufiFinancePaymentsDomainModule))]
public class SufiFinanceShaparakMelliProviderModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClient(MelliPaymentProviderOptions.HttpClientName);
        context.Services.AddTransient<ISufiPaymentProvider, MelliPaymentProvider>();
        Configure<MelliPaymentProviderOptions>(_ => { });
        Configure<SufiPaymentProviderOptions>(options => options.Add(new ProviderDescriptor(MelliPaymentProvider.ProviderKey, "Melli", ["IRR", "IRT"],
        [
            new(MelliPaymentProvider.TerminalIdParameter, "Terminal ID", GatewayParameterType.Text),
            new(MelliPaymentProvider.MerchantIdParameter, "Merchant ID", GatewayParameterType.Text),
            new(MelliPaymentProvider.TerminalKeyParameter, "Terminal key", GatewayParameterType.Secret, IsSecret: true)
        ])));
    }
}
