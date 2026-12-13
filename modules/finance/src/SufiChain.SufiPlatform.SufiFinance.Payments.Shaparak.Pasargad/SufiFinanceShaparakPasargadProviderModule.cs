using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.Pasargad;

[DependsOn(typeof(SufiFinancePaymentsDomainModule))]
public class SufiFinanceShaparakPasargadProviderModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClient(PasargadPaymentProviderOptions.HttpClientName);
        context.Services.AddTransient<ISufiPaymentProvider, PasargadPaymentProvider>();
        Configure<PasargadPaymentProviderOptions>(_ => { });
        Configure<SufiPaymentProviderOptions>(options => options.Add(new ProviderDescriptor(
            PasargadPaymentProvider.ProviderKey, "Pasargad", ["IRR", "IRT"],
            [
                new(PasargadPaymentProvider.UsernameParameter, "Username", GatewayParameterType.Text),
                new(PasargadPaymentProvider.PasswordParameter, "Password", GatewayParameterType.Secret, IsSecret: true),
                new(PasargadPaymentProvider.TerminalNumberParameter, "Terminal number", GatewayParameterType.Text),
                new(PasargadPaymentProvider.DescriptionParameter, "Description", GatewayParameterType.Text, IsRequired: false)
            ], supportsRefund: true)));
    }
}
