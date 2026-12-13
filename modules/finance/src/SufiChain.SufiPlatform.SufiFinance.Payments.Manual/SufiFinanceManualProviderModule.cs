using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Manual;

[DependsOn(typeof(SufiFinancePaymentsDomainModule))]
public class SufiFinanceManualProviderModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddTransient<ISufiPaymentProvider, ManualPaymentProvider>();

        Configure<SufiPaymentProviderOptions>(options =>
        {
            options.Add(new ProviderDescriptor(
                ManualPaymentProvider.ProviderKey,
                "Bank transfer",
                ["IRR", "IRT", "USD", "EUR", "AED", "GBP"],
                [
                    new ProviderParameterDescriptor(
                        ManualPaymentProviderConsts.BankNameParameter,
                        "Bank name",
                        GatewayParameterType.Text),
                    new ProviderParameterDescriptor(
                        ManualPaymentProviderConsts.AccountHolderParameter,
                        "Account holder",
                        GatewayParameterType.Text),
                    new ProviderParameterDescriptor(
                        ManualPaymentProviderConsts.IbanParameter,
                        "IBAN or account number",
                        GatewayParameterType.Text),
                    new ProviderParameterDescriptor(
                        ManualPaymentProviderConsts.InstructionsParameter,
                        "Instructions for the payer",
                        GatewayParameterType.Multiline,
                        IsRequired: false)
                ],
                supportsRefund: false,
                isSandboxOnly: false));
        });
    }
}
