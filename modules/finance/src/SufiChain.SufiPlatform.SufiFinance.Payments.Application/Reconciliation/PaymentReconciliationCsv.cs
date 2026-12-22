using System.Globalization;
using System.Text;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public static class PaymentReconciliationCsv
{
    public static IReadOnlyList<PaymentReportTransaction> Parse(string csv)
    {
        if (csv.IsNullOrWhiteSpace())
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.ReconciliationReportInvalid)
                .WithData("Reason", "Empty");
        }

        var lines = csv.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (lines.Length < 2)
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.ReconciliationReportInvalid)
                .WithData("Reason", "HeaderOnly");
        }

        var delimiter = DetectDelimiter(lines[0]);
        var header = Split(lines[0].TrimStart('\uFEFF'), delimiter);
        var gatewayIndex = Index(header, "gateway_reference", "authority", "شناسه مرجع", "شناسه ارجاع");
        var referenceIndex = Index(header, "provider_reference", "ref_id", "reference_id", "شماره تراکنش", "کد پیگیری");
        var amountIndex = Index(header, "amount", "amount_rials", "مبلغ", "مبلغ (ریال)");
        var currencyIndex = Index(header, "currency", "currency_code", "ارز");
        var statusIndex = Index(header, "status", "وضعیت");
        var dateIndex = Index(header, "created_at", "date", "تاریخ");
        var rialHeader = amountIndex >= 0 && IsRialHeader(header[amountIndex]);
        if (amountIndex < 0 || (gatewayIndex < 0 && referenceIndex < 0))
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.ReconciliationReportInvalid)
                .WithData("Reason", "Header");
        }

        var rows = new List<PaymentReportTransaction>();
        for (var lineNumber = 1; lineNumber < lines.Length; lineNumber++)
        {
            var fields = Split(lines[lineNumber], delimiter);
            var amountText = NormalizeDigits(Field(fields, amountIndex)).Replace(",", string.Empty, StringComparison.Ordinal).Replace(" ", string.Empty, StringComparison.Ordinal);
            if (!decimal.TryParse(amountText, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount) || amount <= 0)
            {
                throw new BusinessException(SufiFinancePaymentsErrorCodes.ReconciliationReportInvalid)
                    .WithData("Line", lineNumber + 1);
            }

            DateTimeOffset? createdAt = null;
            var dateText = Field(fields, dateIndex);
            if (!dateText.IsNullOrWhiteSpace()
                && DateTimeOffset.TryParse(dateText, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed))
            {
                createdAt = parsed;
            }

            var currency = EmptyToNull(Field(fields, currencyIndex));
            if (currency == null && rialHeader)
            {
                currency = "IRR";
            }

            rows.Add(new PaymentReportTransaction(
                EmptyToNull(Field(fields, gatewayIndex)),
                EmptyToNull(Field(fields, referenceIndex)),
                amount,
                currency?.ToUpperInvariant(),
                PaymentReportStatus.Map(Field(fields, statusIndex)),
                createdAt));
        }

        return rows;
    }

    private static bool IsRialHeader(string header)
    {
        var column = header.Trim().TrimStart('\uFEFF');
        return column.Equals("amount_rials", StringComparison.OrdinalIgnoreCase)
            || column.Equals("مبلغ (ریال)", StringComparison.OrdinalIgnoreCase);
    }

    private static char DetectDelimiter(string header)
    {
        var commas = header.Count(character => character == ',');
        var semicolons = header.Count(character => character == ';');
        var tabs = header.Count(character => character == '\t');
        if (semicolons > commas && semicolons >= tabs)
        {
            return ';';
        }

        if (tabs > commas && tabs > semicolons)
        {
            return '\t';
        }

        return ',';
    }

    private static int Index(IReadOnlyList<string> header, params string[] names)
    {
        for (var i = 0; i < header.Count; i++)
        {
            var column = header[i].Trim().TrimStart('\uFEFF');
            if (names.Any(name => string.Equals(column, name, StringComparison.OrdinalIgnoreCase)))
            {
                return i;
            }
        }

        return -1;
    }

    private static List<string> Split(string line, char delimiter)
    {
        var fields = new List<string>();
        var current = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < line.Length; i++)
        {
            var character = line[i];
            if (character == '"')
            {
                if (quoted && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else
                {
                    quoted = !quoted;
                }
            }
            else if (character == delimiter && !quoted)
            {
                fields.Add(current.ToString().Trim());
                current.Clear();
            }
            else
            {
                current.Append(character);
            }
        }

        fields.Add(current.ToString().Trim());
        return fields;
    }

    private static string Field(IReadOnlyList<string> fields, int index)
    {
        return index >= 0 && index < fields.Count ? fields[index] : string.Empty;
    }

    private static string? EmptyToNull(string value) => value.IsNullOrWhiteSpace() ? null : value.Trim();

    private static string NormalizeDigits(string value)
    {
        var chars = value.Select(character => character switch
        {
            '۰' => '0',
            '۱' => '1',
            '۲' => '2',
            '۳' => '3',
            '۴' => '4',
            '۵' => '5',
            '۶' => '6',
            '۷' => '7',
            '۸' => '8',
            '۹' => '9',
            '٠' => '0',
            '١' => '1',
            '٢' => '2',
            '٣' => '3',
            '٤' => '4',
            '٥' => '5',
            '٦' => '6',
            '٧' => '7',
            '٨' => '8',
            '٩' => '9',
            _ => character
        }).ToArray();
        return new string(chars);
    }
}

internal static class PaymentReportStatus
{
    public static PaymentReportRowKind Map(string? status)
    {
        if (status.IsNullOrWhiteSpace())
        {
            return PaymentReportRowKind.Captured;
        }

        var normalized = status.Trim();
        if (normalized.Equals("FAILED", StringComparison.OrdinalIgnoreCase)
            || normalized.Equals("TRASH", StringComparison.OrdinalIgnoreCase)
            || normalized.Contains("cancel", StringComparison.OrdinalIgnoreCase)
            || normalized is "ناموفق")
        {
            return PaymentReportRowKind.Ignored;
        }

        if (normalized.Contains("refund", StringComparison.OrdinalIgnoreCase)
            || normalized.Contains("revers", StringComparison.OrdinalIgnoreCase)
            || normalized is "برگشت" or "استرداد")
        {
            return PaymentReportRowKind.Reversed;
        }

        return PaymentReportRowKind.Captured;
    }
}
