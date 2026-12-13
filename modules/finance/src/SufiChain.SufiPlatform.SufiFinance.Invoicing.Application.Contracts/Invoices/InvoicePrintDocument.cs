using System;
using System.Globalization;
using SufiChain.SufiPlatform.Localization;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;

/// <summary>
/// Read-only print sheet. Amounts come from the stored invoice, never from the current VAT setting.
/// </summary>
public static class InvoicePrintDocument
{
    public static InvoicePrintVatLine Vat(InvoiceDto invoice)
    {
        return new InvoicePrintVatLine(
            invoice.VatEnabledAtIssue,
            invoice.VatPercentAtIssue,
            invoice.TaxAmount,
            invoice.Subtotal,
            invoice.TotalAmount);
    }

    public static bool IsEnabled(string? value)
    {
        return string.Equals(value?.Trim(), "true", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsRightToLeft(CultureInfo culture)
    {
        return culture.TextInfo.IsRightToLeft;
    }

    public static TimeZoneInfo ResolveTimeZone(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return TimeZoneInfo.Utc;
        }

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(value.Trim());
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.Utc;
        }
        catch (InvalidTimeZoneException)
        {
            return TimeZoneInfo.Utc;
        }
    }

    public static string FormatDate(DateTime? value, CultureInfo culture, TimeZoneInfo timeZone)
    {
        if (value is null)
        {
            return string.Empty;
        }

        var utc = value.Value.Kind == DateTimeKind.Local
            ? value.Value.ToUniversalTime()
            : DateTime.SpecifyKind(value.Value, DateTimeKind.Utc);
        var local = TimeZoneInfo.ConvertTimeFromUtc(utc, timeZone);
        if (string.Equals(culture.TwoLetterISOLanguageName, "fa", StringComparison.OrdinalIgnoreCase))
        {
            var calendar = new PersianCalendar();
            var text = calendar.GetYear(local).ToString("0000", CultureInfo.InvariantCulture)
                + "/"
                + calendar.GetMonth(local).ToString("00", CultureInfo.InvariantCulture)
                + "/"
                + calendar.GetDayOfMonth(local).ToString("00", CultureInfo.InvariantCulture);
            return SufiMoneyFormat.LocalizeDigits(text, culture);
        }

        return local.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}

public sealed class InvoicePrintVatLine
{
    public InvoicePrintVatLine(bool enabled, decimal percent, decimal taxAmount, decimal subtotal, decimal totalAmount)
    {
        Enabled = enabled;
        Percent = percent;
        TaxAmount = taxAmount;
        Subtotal = subtotal;
        TotalAmount = totalAmount;
    }

    public bool Enabled { get; }

    public decimal Percent { get; }

    public decimal TaxAmount { get; }

    public decimal Subtotal { get; }

    public decimal TotalAmount { get; }
}
