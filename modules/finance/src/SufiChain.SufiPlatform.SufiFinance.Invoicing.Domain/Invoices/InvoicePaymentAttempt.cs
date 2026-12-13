using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;

public class InvoicePaymentAttempt : Entity<Guid>
{
    public Guid InvoiceId { get; private set; }
    public InvoicePaymentMethod Method { get; private set; }
    public string IdempotencyKey { get; private set; } = string.Empty;
    public Guid? PaymentRequestId { get; private set; }
    public Guid? WalletEntryId { get; private set; }
    public string? ProviderKey { get; private set; }
    public bool Succeeded { get; private set; }
    public string? FailureReason { get; private set; }
    public DateTime OccurredAt { get; private set; }

    /// <summary>Manual USD rate frozen when this payment started. Null when the invoice had no FX line.</summary>
    public decimal? FxRate { get; private set; }

    /// <summary>Original currency of the FX lines, frozen with <see cref="FxRate"/>.</summary>
    public string? OriginalCurrencyCode { get; private set; }

    /// <summary>Original amount (quantity times original unit price) frozen at payment.</summary>
    public decimal? OriginalAmount { get; private set; }

    /// <summary>Settlement-currency total frozen at payment. A later rate change does not rewrite it.</summary>
    public decimal? SettledAmount { get; private set; }

    protected InvoicePaymentAttempt() { }

    public InvoicePaymentAttempt(Guid id, Guid invoiceId, InvoicePaymentMethod method, string idempotencyKey,
        DateTime occurredAt, Guid? paymentRequestId = null, Guid? walletEntryId = null, string? providerKey = null) : base(id)
    {
        InvoiceId = invoiceId;
        Method = method;
        IdempotencyKey = Check.NotNullOrWhiteSpace(idempotencyKey, nameof(idempotencyKey), SufiFinanceInvoicingConsts.IdempotencyKeyLength);
        OccurredAt = occurredAt;
        PaymentRequestId = paymentRequestId;
        WalletEntryId = walletEntryId;
        ProviderKey = providerKey;
    }

    /// <summary>
    /// Freezes the pay-time FX snapshot. A second call leaves the first snapshot in place.
    /// </summary>
    public void FreezeSettlement(decimal? fxRate, string? originalCurrencyCode, decimal originalAmount, decimal settledAmount)
    {
        if (SettledAmount.HasValue)
        {
            return;
        }

        if (fxRate is <= 0m || originalAmount < 0m || settledAmount < 0m)
        {
            throw new BusinessException(SufiFinanceInvoicingErrorCodes.InvalidLineAmount);
        }

        FxRate = fxRate;
        OriginalCurrencyCode = string.IsNullOrWhiteSpace(originalCurrencyCode)
            ? null
            : originalCurrencyCode.Trim().ToUpperInvariant();
        OriginalAmount = originalAmount;
        SettledAmount = settledAmount;
    }

    public void Complete(Guid? paymentRequestId, Guid? walletEntryId, string? providerKey)
    {
        Succeeded = true;
        FailureReason = null;
        PaymentRequestId = paymentRequestId ?? PaymentRequestId;
        WalletEntryId = walletEntryId ?? WalletEntryId;
        ProviderKey = providerKey ?? ProviderKey;
    }

    public void Fail(string? reason)
    {
        if (!Succeeded) FailureReason = Check.Length(reason, nameof(reason), SufiFinanceInvoicingConsts.ReasonLength);
    }
}
