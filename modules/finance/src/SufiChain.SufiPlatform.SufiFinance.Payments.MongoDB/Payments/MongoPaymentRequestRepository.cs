using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiFinance.Payments.MongoDB;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public class MongoPaymentRequestRepository
    : MongoDbRepository<ISufiFinancePaymentsMongoDbContext, PaymentRequest, Guid>, IPaymentRequestRepository
{
    public MongoPaymentRequestRepository(
        IMongoDbContextProvider<ISufiFinancePaymentsMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<PaymentRequest?> FindByTrackingNumberAsync(
        long trackingNumber,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .FirstOrDefaultAsync(
                payment => payment.TrackingNumber == trackingNumber,
                GetCancellationToken(cancellationToken));
    }

    public virtual async Task<PaymentRequest?> FindByCallbackTokenAsync(
        string callbackToken,
        CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
                .FirstOrDefaultAsync(
                    payment => payment.CallbackToken == callbackToken,
                    GetCancellationToken(cancellationToken));
        }
    }

    public virtual async Task<PaymentRequest?> FindByIdempotencyKeyAsync(
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .FirstOrDefaultAsync(
                payment => payment.IdempotencyKey == idempotencyKey,
                GetCancellationToken(cancellationToken));
    }

    public virtual async Task<PaymentRequest?> FindByGatewayReferenceAsync(
        string providerKey,
        string gatewayReference,
        CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
                .FirstOrDefaultAsync(
                    payment => payment.ProviderKey == providerKey && payment.GatewayReference == gatewayReference,
                    GetCancellationToken(cancellationToken));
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
            return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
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
            return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
                .FirstOrDefaultAsync(
                    payment => payment.Id != paymentId
                        && payment.ProviderKey == providerKey
                        && payment.ProviderReference == providerReference,
                    GetCancellationToken(cancellationToken));
        }
    }
}
