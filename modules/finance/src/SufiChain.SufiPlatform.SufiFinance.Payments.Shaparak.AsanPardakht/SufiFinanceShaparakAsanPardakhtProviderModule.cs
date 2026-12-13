using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;
namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.AsanPardakht;
[DependsOn(typeof(SufiFinancePaymentsDomainModule))]
public class SufiFinanceShaparakAsanPardakhtProviderModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClient(AsanPardakhtPaymentProviderOptions.HttpClientName);
        context.Services.AddTransient<ISufiPaymentProvider, AsanPardakhtPaymentProvider>();
        Configure<AsanPardakhtPaymentProviderOptions>(_ => { });
        Configure<SufiPaymentProviderOptions>(options => options.Add(new ProviderDescriptor(AsanPardakhtPaymentProvider.ProviderKey, "AsanPardakht", ["IRR", "IRT"],
        [
            new(AsanPardakhtPaymentProvider.MerchantConfigurationIdParameter, "Merchant configuration ID", GatewayParameterType.Text),
            new(AsanPardakhtPaymentProvider.UsernameParameter, "Username", GatewayParameterType.Text),
            new(AsanPardakhtPaymentProvider.PasswordParameter, "Password", GatewayParameterType.Secret, IsSecret: true),
            new(AsanPardakhtPaymentProvider.KeyParameter, "AES key", GatewayParameterType.Secret, IsSecret: true),
            new(AsanPardakhtPaymentProvider.IvParameter, "AES IV", GatewayParameterType.Secret, IsSecret: true)
        ])));
    }
}
