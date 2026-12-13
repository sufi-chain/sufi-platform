namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public static class PaymentSettlement
{
    public static async Task<bool> HasDuplicateReferenceAsync(
        IPaymentRequestRepository repository,
        PaymentRequest payment,
        string? providerReference,
        CancellationToken cancellationToken = default)
    {
        if (!payment.GatewayReference.IsNullOrWhiteSpace())
        {
            var otherAuthority = await repository.FindOtherByGatewayReferenceAsync(
                payment.Id,
                payment.ProviderKey,
                payment.GatewayReference!,
                cancellationToken);
            if (otherAuthority != null)
            {
                return true;
            }
        }

        if (!providerReference.IsNullOrWhiteSpace())
        {
            var otherReference = await repository.FindOtherByProviderReferenceAsync(
                payment.Id,
                payment.ProviderKey,
                providerReference!,
                cancellationToken);
            if (otherReference != null)
            {
                return true;
            }
        }

        return false;
    }

    public static void ApplyEvidence(PaymentRequest payment, PaymentVerifyResult result)
    {
        payment.RecordSettlementEvidence(result.ProviderReference, result.CardHash, result.MaskedCardPan);
    }
}
