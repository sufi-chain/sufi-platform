using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.Parsian;

[DependsOn(typeof(SufiFinancePaymentsDomainModule))]
public class SufiFinanceShaparakParsianProviderModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClient(ParsianPaymentProviderOptions.HttpClientName);
        context.Services.AddTransient<ISufiPaymentProvider, ShaparakParsianPaymentProvider>();
        Configure<ParsianPaymentProviderOptions>(_ => { });
        Configure<SufiPaymentProviderOptions>(options => options.Add(new ProviderDescriptor(
            ShaparakParsianPaymentProvider.ProviderKey, "Parsian", ["IRR", "IRT"],
            [
                new(ShaparakParsianPaymentProvider.LoginAccountParameter, "Login account", GatewayParameterType.Secret, IsSecret: true),
                new(ShaparakParsianPaymentProvider.AdditionalDataParameter, "Additional data", GatewayParameterType.Text, IsRequired: false),
                new(ShaparakParsianPaymentProvider.OriginatorParameter, "Originator", GatewayParameterType.Text, IsRequired: false)
            ], supportsRefund: true)));
    }
}
