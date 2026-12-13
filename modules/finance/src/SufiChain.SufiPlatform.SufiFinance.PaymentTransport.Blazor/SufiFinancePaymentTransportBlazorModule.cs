using SufiChain.SufiPlatform.SufiFinance.Payments;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiFinance.PaymentTransport;

[DependsOn(typeof(SufiFinancePaymentsApplicationContractsModule))]
public class SufiFinancePaymentTransportBlazorModule : AbpModule
{
}
