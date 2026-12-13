using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Virtual;

public class VirtualPaymentProvider : ISufiPaymentProvider, ITransientDependency
{
    public const string ProviderKey = "Virtual";
    public const string DecisionParameter = "Decision";
    public const string ApprovalDecision = "Approve";
    public const string RejectionDecision = "Reject";

    public virtual string Key => ProviderKey;

    public virtual Task<PaymentRequestResult> RequestAsync(
        PaymentProviderContext context,
        CancellationToken cancellationToken = default)
    {
        EnsureNotProduction(context.Environment);

        var reference = $"virtual-{context.PaymentRequestId:N}";
        var separator = context.CallbackUrl.Contains('?', StringComparison.Ordinal) ? '&' : '?';
        var url = $"{context.CallbackUrl}{separator}virtualReference={Uri.EscapeDataString(reference)}";

        return Task.FromResult(new PaymentRequestResult(
            true,
            reference,
            GatewayTransport.Redirect(url),
            "READY",
            "Payments:Provider:Virtual:Ready"));
    }

    public virtual Task<PaymentVerifyResult> VerifyAsync(
        PaymentCallbackContext context,
        CancellationToken cancellationToken = default)
    {
        EnsureNotProduction(context.Environment);

        context.CallbackValues.TryGetValue(DecisionParameter, out var decision);
        context.CallbackValues.TryGetValue("virtualReference", out var callbackReference);

        if (string.IsNullOrWhiteSpace(context.GatewayReference) ||
            !string.Equals(callbackReference, context.GatewayReference, StringComparison.Ordinal))
        {
            return Task.FromResult(new PaymentVerifyResult(
                false,
                null,
                null,
                "REFERENCE_MISMATCH",
                "Payments:Provider:Virtual:ReferenceMismatch"));
        }

        var approved = string.Equals(decision, ApprovalDecision, StringComparison.OrdinalIgnoreCase);
        var rejected = string.Equals(decision, RejectionDecision, StringComparison.OrdinalIgnoreCase);

        return Task.FromResult(new PaymentVerifyResult(
            approved,
            approved ? context.Amount : null,
            approved ? context.GatewayReference : null,
            approved ? "APPROVED" : rejected ? "REJECTED" : "INVALID_DECISION",
            approved
                ? "Payments:Provider:Virtual:Approved"
                : rejected
                    ? "Payments:Provider:Virtual:Rejected"
                    : "Payments:Provider:Virtual:InvalidDecision"));
    }

    public virtual Task<PaymentRefundResult> RefundAsync(
        PaymentRefundContext context,
        CancellationToken cancellationToken = default)
    {
        EnsureNotProduction(context.Environment);

        return Task.FromResult(new PaymentRefundResult(
            true,
            context.Amount,
            $"virtual-refund-{context.PaymentRequestId:N}",
            "REFUNDED",
            "Payments:Provider:Virtual:Refunded"));
    }

    protected virtual void EnsureNotProduction(GatewayEnvironment environment)
    {
        if (environment == GatewayEnvironment.Production)
        {
            throw new InvalidOperationException("The Virtual payment provider is disabled in Production.");
        }
    }
}
