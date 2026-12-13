using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;
namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.IranKish;
[DependsOn(typeof(SufiFinancePaymentsDomainModule))]
public class SufiFinanceShaparakIranKishProviderModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context) { context.Services.AddHttpClient(IranKishPaymentProviderOptions.HttpClientName); context.Services.AddTransient<ISufiPaymentProvider, ShaparakIranKishPaymentProvider>(); Configure<IranKishPaymentProviderOptions>(_ => { }); Configure<SufiPaymentProviderOptions>(o => o.Add(new(ShaparakIranKishPaymentProvider.ProviderKey, "IranKish", ["IRR", "IRT"], [new(ShaparakIranKishPaymentProvider.TerminalIdParameter, "Terminal ID", GatewayParameterType.Text), new(ShaparakIranKishPaymentProvider.AcceptorIdParameter, "Acceptor ID", GatewayParameterType.Text), new(ShaparakIranKishPaymentProvider.PassPhraseParameter, "Pass phrase", GatewayParameterType.Secret, IsSecret: true), new(ShaparakIranKishPaymentProvider.PublicKeyParameter, "RSA public key", GatewayParameterType.Secret, IsSecret: true)]))); }
}
