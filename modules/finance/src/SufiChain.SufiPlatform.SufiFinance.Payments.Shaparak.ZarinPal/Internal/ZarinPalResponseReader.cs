using System.Text.Json;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.ZarinPal.Internal;

internal sealed class ZarinPalParsedResponse
{
    public int Code { get; init; }
    public string? Authority { get; init; }
    public long? RefId { get; init; }
    public string? RefundRefId { get; init; }
    public string? CardPan { get; init; }
    public string? CardHash { get; init; }
    public string? Body { get; init; }
}

internal static class ZarinPalResponseReader
{
    public static ZarinPalParsedResponse Read(string content, int httpStatusCode)
    {
        try
        {
            using var document = JsonDocument.Parse(content);
            var root = document.RootElement;
            var data = FindObject(root, "data");
            var dataCode = ReadInt(data, "code");
            var errorCode = ReadErrorCode(root);
            var code = dataCode is ZarinPalProtocol.SucceededCode or ZarinPalProtocol.AlreadyVerifiedCode
                ? dataCode.Value
                : errorCode ?? dataCode ?? -1;

            return new ZarinPalParsedResponse
            {
                Code = code,
                Authority = ReadString(data, "authority"),
                RefId = ReadPositiveLong(data, "ref_id"),
                RefundRefId = ReadString(data, "ref_id"),
                CardPan = ReadString(data, "card_pan"),
                CardHash = ReadString(data, "card_hash"),
                Body = content
            };
        }
        catch (JsonException)
        {
            return new ZarinPalParsedResponse { Code = httpStatusCode, Body = content };
        }
    }

    private static JsonElement? FindObject(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return value;
    }

    private static int? ReadErrorCode(JsonElement root)
    {
        if (!root.TryGetProperty("errors", out var errors))
        {
            return null;
        }

        if (errors.ValueKind == JsonValueKind.Object)
        {
            return ReadInt(errors, "code");
        }

        if (errors.ValueKind == JsonValueKind.Array)
        {
            foreach (var error in errors.EnumerateArray())
            {
                var code = ReadInt(error, "code");
                if (code.HasValue)
                {
                    return code;
                }
            }
        }

        return null;
    }

    private static int? ReadInt(JsonElement? element, string name)
    {
        if (element is not JsonElement value
            || !value.TryGetProperty(name, out var property))
        {
            return null;
        }

        if (property.ValueKind == JsonValueKind.Number && property.TryGetInt32(out var number))
        {
            return number;
        }

        if (property.ValueKind == JsonValueKind.String && int.TryParse(property.GetString(), out var parsed))
        {
            return parsed;
        }

        return null;
    }

    private static long? ReadPositiveLong(JsonElement? element, string name)
    {
        if (element is not JsonElement value || !value.TryGetProperty(name, out var property))
        {
            return null;
        }

        if (property.ValueKind == JsonValueKind.Number && property.TryGetInt64(out var number) && number > 0)
        {
            return number;
        }

        if (property.ValueKind == JsonValueKind.String
            && long.TryParse(property.GetString(), out var parsed)
            && parsed > 0)
        {
            return parsed;
        }

        return null;
    }

    private static string? ReadString(JsonElement? element, string name)
    {
        if (element is not JsonElement value
            || !value.TryGetProperty(name, out var property)
            || property.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var text = property.GetString();
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }
}
