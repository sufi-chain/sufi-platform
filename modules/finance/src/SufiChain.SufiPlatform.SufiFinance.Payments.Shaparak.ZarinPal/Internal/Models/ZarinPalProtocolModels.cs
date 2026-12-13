using System.Text.Json.Serialization;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.ZarinPal.Internal.Models;

internal sealed class ZarinPalRequestModel
{
    [JsonPropertyName("merchant_id")]
    public required string MerchantId { get; init; }

    [JsonPropertyName("callback_url")]
    public required string CallbackUrl { get; init; }

    [JsonPropertyName("description")]
    public required string Description { get; init; }

    [JsonPropertyName("amount")]
    public required long Amount { get; init; }

    [JsonPropertyName("mobile")]
    public string? Mobile { get; init; }

    [JsonPropertyName("email")]
    public string? Email { get; init; }
}

internal sealed class ZarinPalVerificationModel
{
    [JsonPropertyName("merchant_id")]
    public required string MerchantId { get; init; }

    [JsonPropertyName("amount")]
    public required long Amount { get; init; }

    [JsonPropertyName("authority")]
    public required string Authority { get; init; }
}

internal sealed class ZarinPalEnvelope<TData>
{
    [JsonPropertyName("data")]
    public TData? Data { get; init; }

    [JsonPropertyName("errors")]
    public List<ZarinPalErrorModel>? Errors { get; init; }
}

internal sealed class ZarinPalErrorModel
{
    [JsonPropertyName("code")]
    public int Code { get; init; }

    [JsonPropertyName("message")]
    public string? Message { get; init; }
}

internal sealed class ZarinPalRequestData
{
    [JsonPropertyName("authority")]
    public string? Authority { get; init; }

    [JsonPropertyName("code")]
    public int Code { get; init; }
}

internal sealed class ZarinPalVerificationData
{
    [JsonPropertyName("code")]
    public int Code { get; init; }

    [JsonPropertyName("ref_id")]
    public long RefId { get; init; }

    [JsonPropertyName("card_pan")]
    public string? CardPan { get; init; }

    [JsonPropertyName("card_hash")]
    public string? CardHash { get; init; }

    [JsonPropertyName("fee_type")]
    public string? FeeType { get; init; }

    [JsonPropertyName("fee")]
    public long Fee { get; init; }
}

internal sealed class ZarinPalRefundRequestModel
{
    [JsonPropertyName("merchant_id")]
    public required string MerchantId { get; init; }

    [JsonPropertyName("authority")]
    public required string Authority { get; init; }

    [JsonPropertyName("amount")]
    public required long Amount { get; init; }
}

internal sealed class ZarinPalRefundData
{
    [JsonPropertyName("code")]
    public int Code { get; init; }

    [JsonPropertyName("ref_id")]
    public string? RefId { get; init; }

    [JsonPropertyName("iban")]
    public string? Iban { get; init; }

    [JsonPropertyName("message")]
    public string? Message { get; init; }
}

internal sealed class ZarinPalMerchantModel
{
    [JsonPropertyName("merchant_id")]
    public required string MerchantId { get; init; }
}

internal sealed class ZarinPalGraphQlRequest
{
    [JsonPropertyName("query")]
    public required string Query { get; init; }

    [JsonPropertyName("variables")]
    public required Dictionary<string, object?> Variables { get; init; }
}
