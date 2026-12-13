using System.Globalization;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Manual;

public class ManualPaymentProvider : ISufiPaymentProvider
{
    public const string ProviderKey = ManualPaymentProviderConsts.ProviderKey;

    public virtual string Key => ProviderKey;

    public virtual Task<PaymentRequestResult> RequestAsync(
        PaymentProviderContext context,
        CancellationToken cancellationToken = default)
    {
        if (!TryReadAccount(context.Parameters, out var bankName, out var accountHolder, out var iban, out var instructions))
        {
            return Task.FromResult(new PaymentRequestResult(
                false,
                null,
                null,
                "MISSING_ACCOUNT",
                "Payments:Provider:Manual:MissingInstructions"));
        }

        var reference = $"manual-{context.PaymentRequestId:N}";
        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [ManualPaymentProviderConsts.BankNameParameter] = bankName,
            [ManualPaymentProviderConsts.AccountHolderParameter] = accountHolder,
            [ManualPaymentProviderConsts.IbanParameter] = iban,
            [ManualPaymentProviderConsts.TrackingNumberParameter] = context.TrackingNumber.ToString(CultureInfo.InvariantCulture),
            [ManualPaymentProviderConsts.AmountParameter] = context.Amount.ToString(CultureInfo.InvariantCulture),
            [ManualPaymentProviderConsts.CurrencyCodeParameter] = context.CurrencyCode
        };
        if (!string.IsNullOrWhiteSpace(instructions))
        {
            fields[ManualPaymentProviderConsts.InstructionsParameter] = instructions;
        }

        return Task.FromResult(new PaymentRequestResult(
            true,
            reference,
            GatewayTransport.Instructions(fields),
            "READY",
            "Payments:Provider:Manual:Ready"));
    }

    public virtual Task<PaymentVerifyResult> VerifyAsync(
        PaymentCallbackContext context,
        CancellationToken cancellationToken = default)
    {
        context.CallbackValues.TryGetValue(ManualPaymentProviderConsts.DecisionParameter, out var decision);
        context.CallbackValues.TryGetValue(ManualPaymentProviderConsts.TransferReferenceParameter, out var transferReference);
        var approved = string.Equals(decision, ManualPaymentProviderConsts.ApprovalDecision, StringComparison.OrdinalIgnoreCase);
        var rejected = string.Equals(decision, ManualPaymentProviderConsts.RejectionDecision, StringComparison.OrdinalIgnoreCase);

        if (approved)
        {
            if (string.IsNullOrWhiteSpace(transferReference))
            {
                return Task.FromResult(new PaymentVerifyResult(
                    false,
                    null,
                    null,
                    "REFERENCE_REQUIRED",
                    SufiFinancePaymentsErrorCodes.ManualTransferRequired));
            }

            return Task.FromResult(new PaymentVerifyResult(
                true,
                context.Amount,
                transferReference.Trim(),
                "APPROVED",
                "Payments:Provider:Manual:Approved"));
        }

        if (rejected)
        {
            return Task.FromResult(new PaymentVerifyResult(
                false,
                null,
                null,
                "REJECTED",
                "Payments:Provider:Manual:Rejected"));
        }

        return Task.FromResult(new PaymentVerifyResult(
            false,
            null,
            null,
            "INVALID_DECISION",
            "Payments:Provider:Manual:InvalidDecision"));
    }

    public virtual Task<PaymentRefundResult> RefundAsync(
        PaymentRefundContext context,
        CancellationToken cancellationToken = default)
    {
        throw new SufiFinanceRefundNotSupportedException(ProviderKey);
    }

    private static bool TryReadAccount(
        IReadOnlyDictionary<string, string> parameters,
        out string bankName,
        out string accountHolder,
        out string iban,
        out string? instructions)
    {
        parameters.TryGetValue(ManualPaymentProviderConsts.BankNameParameter, out var bank);
        parameters.TryGetValue(ManualPaymentProviderConsts.AccountHolderParameter, out var holder);
        parameters.TryGetValue(ManualPaymentProviderConsts.IbanParameter, out var account);
        parameters.TryGetValue(ManualPaymentProviderConsts.InstructionsParameter, out var extra);
        bankName = bank?.Trim() ?? string.Empty;
        accountHolder = holder?.Trim() ?? string.Empty;
        iban = account?.Trim() ?? string.Empty;
        instructions = string.IsNullOrWhiteSpace(extra) ? null : extra.Trim();
        return bankName.Length > 0 && accountHolder.Length > 0 && iban.Length > 0;
    }
}
