using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;

public interface IInvoiceRepository : IRepository<Invoice, Guid>
{
    Task<Invoice?> FindByPaymentRequestIdAsync(Guid paymentRequestId, bool includeDetails = true,
        CancellationToken cancellationToken = default);
    Task<Invoice?> FindByExternalReferenceAsync(string externalReference, bool includeDetails = true,
        CancellationToken cancellationToken = default);
    Task<List<Invoice>> GetListAsync(Guid? customerUserId, string? filter, InvoiceStatus? status,
        string? currencyCode, int skipCount, int maxResultCount, string? sorting,
        CancellationToken cancellationToken = default);
    Task<long> GetCountAsync(Guid? customerUserId, string? filter, InvoiceStatus? status,
        string? currencyCode, CancellationToken cancellationToken = default);
    Task<List<Invoice>> GetExpiredInvoicesAsync(DateTime asOf, int maxResultCount,
        CancellationToken cancellationToken = default);
}
