namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public interface ISufiPaymentProvider
{
    string Key { get; }
    Task<PaymentRequestResult> RequestAsync(PaymentProviderContext context, CancellationToken cancellationToken = default);
    Task<PaymentVerifyResult> VerifyAsync(PaymentCallbackContext context, CancellationToken cancellationToken = default);
    Task<PaymentRefundResult> RefundAsync(PaymentRefundContext context, CancellationToken cancellationToken = default);
}

public interface ISufiPaymentWebhookProvider
{
    Task<PaymentWebhookResult> VerifyWebhookAsync(
        PaymentWebhookContext context,
        CancellationToken cancellationToken = default);
}
