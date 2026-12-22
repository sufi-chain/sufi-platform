using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public sealed record PaymentLedgerPayment(
    Guid Id,
    string? GatewayReference,
    string? ProviderReference,
    decimal Amount,
    string CurrencyCode,
    PaymentStatus Status,
    DateTime SettledAt);

public sealed record PaymentReconciliationDraft(
    PaymentReconciliationBucket Bucket,
    string? GatewayReference,
    string? ReferenceId,
    decimal? ProviderAmount,
    decimal? OurAmount,
    string? CurrencyCode,
    Guid? PaymentRequestId,
    string? Note);

/// <summary>
/// Matches one provider report to the payments already stored.
/// Four buckets: matched, provider-only, ours-only, amount mismatch.
/// </summary>
public static class PaymentReconciliationMatcher
{
    public static IReadOnlyList<PaymentReconciliationDraft> Match(
        IReadOnlyList<PaymentReportTransaction> rows,
        IReadOnlyList<PaymentLedgerPayment> payments)
    {
        var drafts = new List<PaymentReconciliationDraft>();
        var seen = new HashSet<Guid>();
        foreach (var row in rows)
        {
            if (row.Kind == PaymentReportRowKind.Ignored)
            {
                continue;
            }

            var payment = Find(payments, row);
            if (payment == null)
            {
                drafts.Add(new PaymentReconciliationDraft(
                    PaymentReconciliationBucket.ProviderOnly,
                    row.GatewayReference,
                    row.ProviderReference,
                    row.Amount,
                    null,
                    row.CurrencyCode,
                    null,
                    row.Kind == PaymentReportRowKind.Reversed ? "ReversedAtGateway" : "NotRecorded"));
                continue;
            }

            if (!seen.Add(payment.Id))
            {
                continue;
            }

            drafts.Add(Classify(row, payment));
        }

        foreach (var payment in payments)
        {
            if (seen.Contains(payment.Id))
            {
                continue;
            }

            drafts.Add(new PaymentReconciliationDraft(
                PaymentReconciliationBucket.OursOnly,
                payment.GatewayReference,
                payment.ProviderReference,
                null,
                payment.Amount,
                payment.CurrencyCode,
                payment.Id,
                "MissingAtGateway"));
        }

        return drafts;
    }

    private static PaymentReconciliationDraft Classify(
        PaymentReportTransaction row,
        PaymentLedgerPayment payment)
    {
        var amountsEqual = AmountsEqual(payment.Amount, payment.CurrencyCode, row.Amount, row.CurrencyCode);
        var currencyFailed = !amountsEqual
            && !row.CurrencyCode.IsNullOrWhiteSpace()
            && !AreComparableCurrencies(payment.CurrencyCode, row.CurrencyCode);
        var reversedHere = payment.Status is PaymentStatus.Refunded or PaymentStatus.RefundRequested;
        string? note = null;
        var mismatch = !amountsEqual;
        if (row.Kind == PaymentReportRowKind.Reversed)
        {
            if (reversedHere && amountsEqual)
            {
                mismatch = false;
            }
            else if (!reversedHere)
            {
                mismatch = true;
                note = "ReversedAtGateway";
            }
        }
        else if (mismatch && currencyFailed)
        {
            note = "Currency";
        }
        else if (mismatch)
        {
            note = "Amount";
        }

        return new PaymentReconciliationDraft(
            mismatch ? PaymentReconciliationBucket.AmountMismatch : PaymentReconciliationBucket.Matched,
            row.GatewayReference ?? payment.GatewayReference,
            row.ProviderReference ?? payment.ProviderReference,
            row.Amount,
            payment.Amount,
            payment.CurrencyCode,
            payment.Id,
            note);
    }

    private static PaymentLedgerPayment? Find(
        IReadOnlyList<PaymentLedgerPayment> payments,
        PaymentReportTransaction row)
    {
        if (!row.GatewayReference.IsNullOrWhiteSpace())
        {
            var byGateway = payments.FirstOrDefault(payment =>
                string.Equals(payment.GatewayReference, row.GatewayReference, StringComparison.Ordinal));
            if (byGateway != null)
            {
                return byGateway;
            }
        }

        if (!row.ProviderReference.IsNullOrWhiteSpace())
        {
            return payments.FirstOrDefault(payment =>
                string.Equals(payment.ProviderReference, row.ProviderReference, StringComparison.Ordinal));
        }

        return null;
    }

    private static bool AmountsEqual(
        decimal ourAmount,
        string ourCurrency,
        decimal providerAmount,
        string? providerCurrency)
    {
        if (providerCurrency.IsNullOrWhiteSpace()
            || string.Equals(ourCurrency, providerCurrency, StringComparison.OrdinalIgnoreCase))
        {
            return ourAmount == providerAmount;
        }

        if (TryToRials(ourAmount, ourCurrency, out var ourRials)
            && TryToRials(providerAmount, providerCurrency, out var providerRials))
        {
            return ourRials == providerRials;
        }

        return false;
    }

    private static bool AreComparableCurrencies(string ourCurrency, string? providerCurrency)
    {
        return TryToRials(1m, ourCurrency, out _) && TryToRials(1m, providerCurrency, out _);
    }

    private static bool TryToRials(decimal amount, string? currencyCode, out decimal rials)
    {
        rials = 0;
        if (currencyCode.IsNullOrWhiteSpace())
        {
            return false;
        }

        switch (currencyCode.Trim().ToUpperInvariant())
        {
            case "IRR":
                rials = amount;
                return true;
            case "IRT":
                rials = amount * 10m;
                return true;
            default:
                return false;
        }
    }
}
