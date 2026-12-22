using System.Globalization;
using System.Text.Json;
using SufiChain.SufiPlatform.SufiFinance.Payments;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.ZarinPal.Internal;

internal static class ZarinPalRecoveryReader
{
    public static ZarinPalUnverifiedInquiry ReadUnverified(string content, int httpStatusCode)
    {
        try
        {
            using var document = JsonDocument.Parse(content);
            var root = document.RootElement;
            var data = Object(root, "data");
            var code = ReadCode(data) ?? ReadErrorCode(root) ?? httpStatusCode;
            if (code is not (ZarinPalProtocol.SucceededCode or ZarinPalProtocol.AlreadyVerifiedCode))
            {
                return new ZarinPalUnverifiedInquiry(false, code, []);
            }

            var authorities = new List<ZarinPalUnverifiedAuthority>();
            if (data is JsonElement dataElement
                && dataElement.TryGetProperty("authorities", out var list)
                && list.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in list.EnumerateArray())
                {
                    var authority = ReadString(item, "authority");
                    var amount = ReadLong(item, "amount");
                    if (!string.IsNullOrWhiteSpace(authority) && amount is > 0)
                    {
                        authorities.Add(new ZarinPalUnverifiedAuthority(authority, amount.Value));
                    }
                }
            }

            return new ZarinPalUnverifiedInquiry(true, code, authorities);
        }
        catch (JsonException)
        {
            return new ZarinPalUnverifiedInquiry(false, httpStatusCode, []);
        }
    }

    public static PaymentReportPull ReadSessions(string content, int httpStatusCode)
    {
        try
        {
            using var document = JsonDocument.Parse(content);
            var root = document.RootElement;
            if (root.TryGetProperty("errors", out var errors)
                && errors.ValueKind == JsonValueKind.Array
                && errors.GetArrayLength() > 0)
            {
                return new PaymentReportPull(false, "ZarinPalReportUnavailable", []);
            }

            if (!root.TryGetProperty("data", out var data)
                || data.ValueKind != JsonValueKind.Object
                || !data.TryGetProperty("Session", out var sessions)
                || sessions.ValueKind != JsonValueKind.Array)
            {
                return new PaymentReportPull(false, "ZarinPalReportUnavailable", []);
            }

            var rows = new List<PaymentReportTransaction>();
            foreach (var session in sessions.EnumerateArray())
            {
                var amount = ReadLong(session, "amount");
                if (amount is not > 0)
                {
                    continue;
                }

                rows.Add(new PaymentReportTransaction(
                    ReadString(session, "authority"),
                    ReadString(session, "reference_id") ?? ReadLong(session, "reference_id")?.ToString(CultureInfo.InvariantCulture),
                    amount.Value,
                    "IRR",
                    MapStatus(ReadString(session, "status")),
                    ReadTimestamp(session, "created_at")));
            }

            return new PaymentReportPull(true, null, rows);
        }
        catch (JsonException)
        {
            return new PaymentReportPull(false, "ZarinPalReportUnavailable", []);
        }
    }

    public static PaymentReportRowKind MapStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return PaymentReportRowKind.Captured;
        }

        var normalized = status.Trim();
        if (normalized.Equals("PAID", StringComparison.OrdinalIgnoreCase)
            || normalized.Equals("VERIFIED", StringComparison.OrdinalIgnoreCase)
            || normalized.Equals("ACTIVE", StringComparison.OrdinalIgnoreCase)
            || normalized is "موفق" or "تایید شده" or "تأیید شده")
        {
            return PaymentReportRowKind.Captured;
        }

        if (normalized.Contains("refund", StringComparison.OrdinalIgnoreCase)
            || normalized.Contains("revers", StringComparison.OrdinalIgnoreCase)
            || normalized is "برگشت" or "استرداد")
        {
            return PaymentReportRowKind.Reversed;
        }

        if (normalized.Equals("FAILED", StringComparison.OrdinalIgnoreCase)
            || normalized.Equals("TRASH", StringComparison.OrdinalIgnoreCase)
            || normalized.Contains("cancel", StringComparison.OrdinalIgnoreCase)
            || normalized is "ناموفق")
        {
            return PaymentReportRowKind.Ignored;
        }

        return PaymentReportRowKind.Captured;
    }

    private static JsonElement? Object(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return value;
    }

    private static int? ReadCode(JsonElement? element)
    {
        if (element is not JsonElement value || !value.TryGetProperty("code", out var property))
        {
            return null;
        }

        if (property.ValueKind == JsonValueKind.Number && property.TryGetInt32(out var number))
        {
            return number;
        }

        if (property.ValueKind == JsonValueKind.String
            && int.TryParse(property.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
        {
            return parsed;
        }

        return null;
    }

    private static int? ReadErrorCode(JsonElement root)
    {
        if (!root.TryGetProperty("errors", out var errors))
        {
            return null;
        }

        if (errors.ValueKind == JsonValueKind.Object)
        {
            return ReadCode(errors);
        }

        if (errors.ValueKind == JsonValueKind.Array)
        {
            foreach (var error in errors.EnumerateArray())
            {
                var code = ReadCode(error);
                if (code.HasValue)
                {
                    return code;
                }
            }
        }

        return null;
    }

    private static long? ReadLong(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var property))
        {
            return null;
        }

        if (property.ValueKind == JsonValueKind.Number && property.TryGetInt64(out var number))
        {
            return number;
        }

        if (property.ValueKind == JsonValueKind.String
            && long.TryParse(property.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
        {
            return parsed;
        }

        return null;
    }

    private static string? ReadString(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var property) || property.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var text = property.GetString();
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }

    private static DateTimeOffset? ReadTimestamp(JsonElement element, string name)
    {
        var text = ReadString(element, name);
        if (text == null)
        {
            return null;
        }

        return DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed)
            ? parsed
            : null;
    }
}
