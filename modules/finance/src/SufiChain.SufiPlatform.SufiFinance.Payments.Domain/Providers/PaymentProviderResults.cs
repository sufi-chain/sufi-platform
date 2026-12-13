namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public sealed record PaymentRequestResult(
    bool Succeeded,
    string? GatewayReference,
    GatewayTransport? Transport,
    string? RawCode = null,
    string? MessageKey = null);

public sealed record PaymentVerifyResult(
    bool Succeeded,
    decimal? VerifiedAmount,
    string? ProviderReference,
    string? RawCode = null,
    string? MessageKey = null,
    string? CardHash = null,
    string? MaskedCardPan = null);

public sealed record PaymentRefundResult(
    bool Succeeded,
    decimal? RefundedAmount,
    string? ProviderRefundReference,
    string? RawCode = null,
    string? MessageKey = null);

public sealed record PaymentWebhookResult(
    bool Succeeded,
    string? GatewayReference,
    decimal? VerifiedAmount,
    string? CurrencyCode,
    string? ProviderReference,
    string? EventId,
    string? RawCode = null,
    string? MessageKey = null);
