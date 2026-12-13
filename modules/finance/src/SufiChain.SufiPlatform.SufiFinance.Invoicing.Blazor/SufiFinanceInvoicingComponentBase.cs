using System.Globalization;
using SufiChain.SufiPlatform.Localization;
using SufiChain.SufiPlatform.SufiFinance.Localization;
using SufiChain.SufiPlatform.SufiFinance.Payments;
using SufiChain.SufiPlatform.UI.Blazor;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing.Blazor;

public abstract class SufiFinanceInvoicingComponentBase : SufiComponentBase
{
    protected SufiFinanceInvoicingComponentBase()
    {
        LocalizationResource = typeof(SufiFinanceResource);
    }

    /// <summary>Two decimals, culture grouping, Persian digits under fa (sufi-chain#193 G-326).</summary>
    protected static string FormatAmount(decimal amount) => SufiMoneyFormat.Format(amount);

    protected string FormatVatSummary(InvoiceDto invoice)
    {
        if (invoice.Status == InvoiceStatus.Draft)
        {
            var preview = invoice.LineItems.Select(line => line.TaxRate).DefaultIfEmpty(0m).Max();
            if (preview > 0m)
            {
                return $"{FormatVatPercent(preview)} · {L["Invoicing:VatAppliedAtIssue"]}";
            }

            return L["Invoicing:VatAppliedAtIssue"];
        }

        return invoice.VatEnabledAtIssue
            ? FormatVatPercent(invoice.VatPercentAtIssue)
            : L["Invoicing:NoVat"];
    }

    protected string FormatVatPercent(decimal percent) =>
        string.Format(
            CultureInfo.CurrentCulture,
            L["Invoicing:VatPercent"],
            SufiMoneyFormat.LocalizeDigits(percent.ToString("0.##", CultureInfo.CurrentCulture)));

    /// <summary>
    /// In progress, succeeded, or failed. An open attempt has no failure reason and is not «Failed».
    /// </summary>
    protected string FormatAttemptOutcome(InvoicePaymentAttemptDto attempt)
    {
        var key = InvoiceAttemptLabels.OutcomeKey(attempt.Succeeded, attempt.FailureReason);
        if (key == "Failed" && !string.IsNullOrWhiteSpace(attempt.FailureReason))
        {
            return $"{L["Failed"]} — {attempt.FailureReason}";
        }

        return L[key];
    }

    protected string? FormatFxLine(InvoiceLineItemDto line, string invoiceCurrency)
    {
        if (string.IsNullOrWhiteSpace(line.OriginalCurrencyCode) || line.FxRate is not > 0)
        {
            return null;
        }

        var rate = line.FxRate.Value.ToString("0.####", CultureInfo.InvariantCulture);
        var original = SufiFinanceAmountFormat.Format((line.OriginalUnitPrice ?? 0m) * line.Quantity, line.OriginalCurrencyCode);
        return $"{L["Invoicing:FxLine"]}: 1 {line.OriginalCurrencyCode} = {SufiMoneyFormat.LocalizeDigits(rate)} {invoiceCurrency} · {original}";
    }

    protected string? FormatFxAttempt(InvoicePaymentAttemptDto attempt, string invoiceCurrency)
    {
        if (attempt.FxRate is not > 0 || string.IsNullOrWhiteSpace(attempt.OriginalCurrencyCode))
        {
            return null;
        }

        var rate = SufiMoneyFormat.LocalizeDigits(attempt.FxRate.Value.ToString("0.####", CultureInfo.InvariantCulture));
        return $"{L["Invoicing:FxAtPayment"]}: {rate}, {SufiFinanceAmountFormat.Format(attempt.OriginalAmount ?? 0m, attempt.OriginalCurrencyCode)} → {SufiFinanceAmountFormat.Format(attempt.SettledAmount ?? 0m, invoiceCurrency)}";
    }
}

public static class InvoiceAttemptLabels
{
    public static string OutcomeKey(bool succeeded, string? failureReason)
    {
        if (succeeded)
        {
            return "Success";
        }

        if (string.IsNullOrWhiteSpace(failureReason))
        {
            return "InvoiceStatus:WaitingForPayment";
        }

        return failureReason switch
        {
            ManualTransferSettings.RejectedByAdmin => "Payments:RejectedByAdmin",
            ManualTransferSettings.CancelledByPayer => "Payments:CancelledByPayer",
            ManualTransferSettings.Expired => "Payments:ManualTransferExpired",
            _ when failureReason.Contains(':') => failureReason,
            _ => "Failed"
        };
    }
}
