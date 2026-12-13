using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public sealed record ZarinPalLedgerPayment(
    Guid Id,
    string? Authority,
    string? ProviderReference,
    decimal Amount,
    string CurrencyCode,
    PaymentStatus Status,
    DateTime SettledAt);

public sealed record ZarinPalReconciliationDraft(
    ZarinPalReconciliationBucket Bucket,
    string? Authority,
    string? ReferenceId,
    long? AmountRials,
    decimal? OurAmount,
    string? CurrencyCode,
    Guid? PaymentRequestId,
    string? Note);

/// <summary>
/// Matches one ZarinPal report to the payments we already stored.
/// Four buckets: matched, ZarinPal-only, ours-only, amount mismatch.
/// </summary>
public static class ZarinPalReconciliationMatcher
{
    public static IReadOnlyList<ZarinPalReconciliationDraft> Match(
        IReadOnlyList<ZarinPalReportTransaction> rows,
        IReadOnlyList<ZarinPalLedgerPayment> payments,
        Func<decimal, string, long> toRials)
    {
        var drafts = new List<ZarinPalReconciliationDraft>();
        var seen = new HashSet<Guid>();
        foreach (var row in rows)
        {
            if (row.Kind == ZarinPalReportRowKind.Ignored)
            {
                continue;
            }

            var payment = Find(payments, row);
            if (payment == null)
            {
                drafts.Add(new ZarinPalReconciliationDraft(
                    ZarinPalReconciliationBucket.ZarinPalOnly,
                    row.Authority,
                    row.ReferenceId,
                    row.AmountRials,
                    null,
                    null,
                    null,
                    row.Kind == ZarinPalReportRowKind.Reversed ? "ReversedAtGateway" : "NotRecorded"));
                continue;
            }

            if (!seen.Add(payment.Id))
            {
                continue;
            }

            drafts.Add(Classify(row, payment, toRials));
        }

        foreach (var payment in payments)
        {
            if (seen.Contains(payment.Id))
            {
                continue;
            }

            drafts.Add(new ZarinPalReconciliationDraft(
                ZarinPalReconciliationBucket.OursOnly,
                payment.Authority,
                payment.ProviderReference,
                null,
                payment.Amount,
                payment.CurrencyCode,
                payment.Id,
                "MissingAtGateway"));
        }

        return drafts;
    }

    private static ZarinPalReconciliationDraft Classify(
        ZarinPalReportTransaction row,
        ZarinPalLedgerPayment payment,
        Func<decimal, string, long> toRials)
    {
        long? ourRials = null;
        var currencyFailed = false;
        try
        {
            ourRials = toRials(payment.Amount, payment.CurrencyCode);
        }
        catch (InvalidOperationException)
        {
            currencyFailed = true;
        }

        var reversedHere = payment.Status is PaymentStatus.Refunded or PaymentStatus.RefundRequested;
        string? note = null;
        var mismatch = currencyFailed || ourRials != row.AmountRials;
        if (row.Kind == ZarinPalReportRowKind.Reversed)
        {
            if (reversedHere && !currencyFailed && ourRials == row.AmountRials)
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

        return new ZarinPalReconciliationDraft(
            mismatch ? ZarinPalReconciliationBucket.AmountMismatch : ZarinPalReconciliationBucket.Matched,
            row.Authority ?? payment.Authority,
            row.ReferenceId ?? payment.ProviderReference,
            row.AmountRials,
            payment.Amount,
            payment.CurrencyCode,
            payment.Id,
            note);
    }

    private static ZarinPalLedgerPayment? Find(
        IReadOnlyList<ZarinPalLedgerPayment> payments,
        ZarinPalReportTransaction row)
    {
        if (!row.Authority.IsNullOrWhiteSpace())
        {
            var byAuthority = payments.FirstOrDefault(payment =>
                string.Equals(payment.Authority, row.Authority, StringComparison.Ordinal));
            if (byAuthority != null)
            {
                return byAuthority;
            }
        }

        if (!row.ReferenceId.IsNullOrWhiteSpace())
        {
            return payments.FirstOrDefault(payment =>
                string.Equals(payment.ProviderReference, row.ReferenceId, StringComparison.Ordinal));
        }

        return null;
    }
}
