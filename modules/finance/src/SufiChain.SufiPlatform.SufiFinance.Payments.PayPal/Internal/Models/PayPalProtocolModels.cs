using System.Text.Json;
using System.Text.Json.Serialization;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.PayPal.Internal.Models;

internal sealed class PayPalAccessTokenResponse
{
    [JsonPropertyName("access_token")] public string? AccessToken { get; set; }
}

internal sealed class PayPalOrderResponse
{
    [JsonPropertyName("id")] public string? Id { get; set; }
    [JsonPropertyName("status")] public string? Status { get; set; }
    [JsonPropertyName("links")] public List<PayPalLink> Links { get; set; } = [];
    [JsonPropertyName("purchase_units")] public List<PayPalPurchaseUnitResponse> PurchaseUnits { get; set; } = [];
}

internal sealed class PayPalLink
{
    [JsonPropertyName("href")] public string? Href { get; set; }
    [JsonPropertyName("rel")] public string? Rel { get; set; }
}

internal sealed class PayPalPurchaseUnitResponse
{
    [JsonPropertyName("payments")] public PayPalPayments? Payments { get; set; }
}

internal sealed class PayPalPayments
{
    [JsonPropertyName("captures")] public List<PayPalCapture> Captures { get; set; } = [];
}

internal sealed class PayPalCapture
{
    [JsonPropertyName("id")] public string? Id { get; set; }
    [JsonPropertyName("status")] public string? Status { get; set; }
    [JsonPropertyName("amount")] public PayPalMoney? Amount { get; set; }
}

internal sealed class PayPalMoney
{
    [JsonPropertyName("currency_code")] public string? CurrencyCode { get; set; }
    [JsonPropertyName("value")] public string? Value { get; set; }
}

internal sealed class PayPalWebhookVerificationResponse
{
    [JsonPropertyName("verification_status")] public string? VerificationStatus { get; set; }
}

internal sealed class PayPalWebhookEvent
{
    [JsonPropertyName("id")] public string? Id { get; set; }
    [JsonPropertyName("event_type")] public string? EventType { get; set; }
    [JsonPropertyName("resource")] public JsonElement Resource { get; set; }
}
