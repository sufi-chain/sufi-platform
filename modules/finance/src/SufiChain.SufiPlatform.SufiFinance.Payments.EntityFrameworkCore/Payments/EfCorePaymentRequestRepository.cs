using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiFinance.Payments.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public class EfCorePaymentRequestRepository
    : EfCoreRepository<ISufiFinancePaymentsDbContext, PaymentRequest, Guid>, IPaymentRequestRepository
{
    public EfCorePaymentRequestRepository(
        IDbContextProvider<ISufiFinancePaymentsDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public override async Task<IQueryable<PaymentRequest>> WithDetailsAsync()
    {
        return (await GetQueryableAsync()).Include(payment => payment.Attempts);
    }

    public virtual Task<PaymentRequest?> FindByTrackingNumberAsync(
        long trackingNumber,
        CancellationToken cancellationToken = default)
    {
        return FindAsync(payment => payment.TrackingNumber == trackingNumber, true, cancellationToken);
    }

    public virtual async Task<PaymentRequest?> FindByCallbackTokenAsync(
        string callbackToken,
        CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            return await (await GetQueryableAsync())
                .Include(payment => payment.Attempts)
                .FirstOrDefaultAsync(
                    payment => payment.CallbackToken == callbackToken,
                    GetCancellationToken(cancellationToken));
        }
    }

    public virtual Task<PaymentRequest?> FindByIdempotencyKeyAsync(
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        return FindAsync(payment => payment.IdempotencyKey == idempotencyKey, true, cancellationToken);
    }

    public virtual async Task<PaymentRequest?> FindByGatewayReferenceAsync(
        string providerKey,
        string gatewayReference,
        CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            return await FindAsync(
                payment => payment.ProviderKey == providerKey && payment.GatewayReference == gatewayReference,
                true,
                cancellationToken);
        }
    }

    public virtual async Task<PaymentRequest?> FindOtherByGatewayReferenceAsync(
        Guid paymentId,
        string providerKey,
        string gatewayReference,
        CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            return await (await GetQueryableAsync())
                .FirstOrDefaultAsync(
                    payment => payment.Id != paymentId
                        && payment.ProviderKey == providerKey
                        && payment.GatewayReference == gatewayReference,
                    GetCancellationToken(cancellationToken));
        }
    }

    public virtual async Task<PaymentRequest?> FindOtherByProviderReferenceAsync(
        Guid paymentId,
        string providerKey,
        string providerReference,
        CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            return await (await GetQueryableAsync())
                .FirstOrDefaultAsync(
                    payment => payment.Id != paymentId
                        && payment.ProviderKey == providerKey
                        && payment.ProviderReference == providerReference,
                    GetCancellationToken(cancellationToken));
        }
    }
}
