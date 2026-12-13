using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.Saman;

[DependsOn(typeof(SufiFinancePaymentsDomainModule))]
public class SufiFinanceShaparakSamanProviderModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClient(SamanPaymentProviderOptions.HttpClientName);
        context.Services.AddTransient<ISufiPaymentProvider, ShaparakSamanPaymentProvider>();
        Configure<SamanPaymentProviderOptions>(_ => { });
        Configure<SufiPaymentProviderOptions>(options => options.Add(new ProviderDescriptor(
            ShaparakSamanPaymentProvider.ProviderKey, "Saman", ["IRR", "IRT"],
            [
                new(ShaparakSamanPaymentProvider.TerminalIdParameter, "Terminal ID", GatewayParameterType.Text),
                new(ShaparakSamanPaymentProvider.CellNumberParameter, "Payer mobile", GatewayParameterType.Text, IsRequired: false)
            ], supportsRefund: true)));
    }
}
