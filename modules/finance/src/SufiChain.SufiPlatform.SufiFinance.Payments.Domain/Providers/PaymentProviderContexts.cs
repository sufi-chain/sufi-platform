namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public sealed record PaymentProviderContext(
    Guid PaymentRequestId,
    long TrackingNumber,
    decimal Amount,
    string CurrencyCode,
    string CallbackUrl,
    GatewayEnvironment Environment,
    IReadOnlyDictionary<string, string> Parameters);

public sealed record PaymentCallbackContext(
    Guid PaymentRequestId,
    long TrackingNumber,
    decimal Amount,
    string CurrencyCode,
    string? GatewayReference,
    GatewayEnvironment Environment,
    IReadOnlyDictionary<string, string> Parameters,
    IReadOnlyDictionary<string, string> CallbackValues);

public sealed record PaymentRefundContext(
    Guid PaymentRequestId,
    long TrackingNumber,
    decimal Amount,
    string CurrencyCode,
    string GatewayReference,
    GatewayEnvironment Environment,
    IReadOnlyDictionary<string, string> Parameters);

public sealed record PaymentWebhookContext(
    string Body,
    IReadOnlyDictionary<string, string> Headers,
    GatewayEnvironment Environment,
    IReadOnlyDictionary<string, string> Parameters);
