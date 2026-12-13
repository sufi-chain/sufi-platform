using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;

public interface IInvoiceFxRepricer : ITransientDependency
{
    Task RepricePendingAsync(Invoice invoice, CancellationToken cancellationToken = default);
}
