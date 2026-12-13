namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public interface IPaymentPublicBaseUrlResolver
{
    Task<string> ResolveAsync(Guid? tenantId, CancellationToken cancellationToken = default);
}
