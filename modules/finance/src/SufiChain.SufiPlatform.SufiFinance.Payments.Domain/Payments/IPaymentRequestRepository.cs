using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public interface IPaymentRequestRepository : IRepository<PaymentRequest, Guid>
{
    Task<PaymentRequest?> FindByTrackingNumberAsync(long trackingNumber, CancellationToken cancellationToken = default);
    Task<PaymentRequest?> FindByCallbackTokenAsync(string callbackToken, CancellationToken cancellationToken = default);
    Task<PaymentRequest?> FindByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default);
    Task<PaymentRequest?> FindByGatewayReferenceAsync(
        string providerKey,
        string gatewayReference,
        CancellationToken cancellationToken = default);

    Task<PaymentRequest?> FindOtherByGatewayReferenceAsync(
        Guid paymentId,
        string providerKey,
        string gatewayReference,
        CancellationToken cancellationToken = default);

    Task<PaymentRequest?> FindOtherByProviderReferenceAsync(
        Guid paymentId,
        string providerKey,
        string providerReference,
        CancellationToken cancellationToken = default);
}
