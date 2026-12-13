using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiFinance.Invoicing.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;

public class EfCoreInvoiceRepository
    : EfCoreRepository<ISufiFinanceInvoicingDbContext, Invoice, Guid>, IInvoiceRepository
{
    public EfCoreInvoiceRepository(IDbContextProvider<ISufiFinanceInvoicingDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public override async Task<IQueryable<Invoice>> WithDetailsAsync()
    {
        return (await GetQueryableAsync())
            .Include(invoice => invoice.LineItems)
            .Include(invoice => invoice.PaymentAttempts);
    }

    public virtual async Task<Invoice?> FindByPaymentRequestIdAsync(
        Guid paymentRequestId,
        bool includeDetails = true,
        CancellationToken cancellationToken = default)
    {
        var queryable = includeDetails ? await WithDetailsAsync() : await GetQueryableAsync();
        return await queryable.FirstOrDefaultAsync(
            invoice => invoice.PaymentRequestId == paymentRequestId ||
                       invoice.PaymentAttempts.Any(attempt => attempt.PaymentRequestId == paymentRequestId),
            GetCancellationToken(cancellationToken));
    }

    public virtual async Task<Invoice?> FindByExternalReferenceAsync(
        string externalReference,
        bool includeDetails = true,
        CancellationToken cancellationToken = default)
    {
        var queryable = includeDetails ? await WithDetailsAsync() : await GetQueryableAsync();
        return await queryable.FirstOrDefaultAsync(
            invoice => invoice.ExternalReference == externalReference,
            GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<Invoice>> GetListAsync(
        Guid? customerUserId,
        string? filter,
        InvoiceStatus? status,
        string? currencyCode,
        int skipCount,
        int maxResultCount,
        string? sorting,
        CancellationToken cancellationToken = default)
    {
        var queryable = ApplyFilters(
            await GetQueryableAsync(), customerUserId, filter, status, currencyCode);

        queryable = string.Equals(sorting, "dueDate", StringComparison.OrdinalIgnoreCase)
            ? queryable.OrderBy(invoice => invoice.DueDate)
            : string.Equals(sorting, "totalAmount", StringComparison.OrdinalIgnoreCase)
                ? queryable.OrderBy(invoice => invoice.TotalAmount)
                : string.Equals(sorting, "totalAmount desc", StringComparison.OrdinalIgnoreCase)
                    ? queryable.OrderByDescending(invoice => invoice.TotalAmount)
                    : queryable.OrderByDescending(invoice => invoice.CreationTime);

        return await queryable.Skip(skipCount).Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<long> GetCountAsync(
        Guid? customerUserId,
        string? filter,
        InvoiceStatus? status,
        string? currencyCode,
        CancellationToken cancellationToken = default)
    {
        return await ApplyFilters(
                await GetQueryableAsync(), customerUserId, filter, status, currencyCode)
            .LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<Invoice>> GetExpiredInvoicesAsync(
        DateTime asOf,
        int maxResultCount,
        CancellationToken cancellationToken = default)
    {
        return await (await WithDetailsAsync())
            .Where(invoice =>
                (invoice.Status == InvoiceStatus.Pending ||
                 invoice.Status == InvoiceStatus.WaitingForPayment) &&
                invoice.DueDate != null &&
                invoice.DueDate <= asOf)
            .OrderBy(invoice => invoice.DueDate)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    protected virtual IQueryable<Invoice> ApplyFilters(
        IQueryable<Invoice> queryable,
        Guid? customerUserId,
        string? filter,
        InvoiceStatus? status,
        string? currencyCode)
    {
        return queryable
            .WhereIf(customerUserId.HasValue, invoice => invoice.CustomerUserId == customerUserId)
            .WhereIf(!string.IsNullOrWhiteSpace(filter), invoice =>
                invoice.InvoiceNumber.Contains(filter!) ||
                invoice.Description.Contains(filter!) ||
                (invoice.ExternalReference != null && invoice.ExternalReference.Contains(filter!)))
            .WhereIf(status.HasValue, invoice => invoice.Status == status)
            .WhereIf(!string.IsNullOrWhiteSpace(currencyCode), invoice => invoice.CurrencyCode == currencyCode);
    }
}
