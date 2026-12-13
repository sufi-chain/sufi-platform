using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Virtual;

[DependsOn(typeof(SufiFinancePaymentsDomainModule))]
public class SufiFinanceVirtualProviderModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddTransient<ISufiPaymentProvider, VirtualPaymentProvider>();

        Configure<SufiPaymentProviderOptions>(options =>
        {
            options.Add(new ProviderDescriptor(
                VirtualPaymentProvider.ProviderKey,
                "Virtual",
                ["IRR", "IRT"],
                supportsRefund: true,
                isSandboxOnly: true));
        });
    }
}
