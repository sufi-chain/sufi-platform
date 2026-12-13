namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public interface IPaymentTrackingNumberProvider
{
    Task<long> GetNextAsync(Guid? tenantId, CancellationToken cancellationToken = default);
}
