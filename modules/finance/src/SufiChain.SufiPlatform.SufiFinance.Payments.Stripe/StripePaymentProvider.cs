using System.Globalization;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Stripe;

public class StripePaymentProvider : ISufiPaymentProvider, ISufiPaymentWebhookProvider, ITransientDependency
{
    public const string ProviderKey = "Stripe";
    public const string SecretKeyParameter = "SecretKey";
    public const string PublishableKeyParameter = "PublishableKey";
    public const string WebhookSecretParameter = "WebhookSecret";

    public static readonly IReadOnlyCollection<string> SupportedCurrencies =
    [
        "AUD", "CAD", "CHF", "CZK", "DKK", "EUR", "GBP", "HKD", "HUF", "JPY",
        "NOK", "NZD", "PLN", "SEK", "SGD", "USD"
    ];

    private static readonly HashSet<string> ZeroDecimalCurrencies =
        new(StringComparer.OrdinalIgnoreCase) { "JPY" };
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    protected IHttpClientFactory HttpClientFactory { get; }
    protected StripePaymentProviderOptions Options { get; }
    protected TimeProvider TimeProvider { get; }
    public virtual string Key => ProviderKey;

    public StripePaymentProvider(
        IHttpClientFactory httpClientFactory,
        IOptions<StripePaymentProviderOptions> options,
        TimeProvider? timeProvider = null)
    {
        HttpClientFactory = httpClientFactory;
        Options = options.Value;
        TimeProvider = timeProvider ?? global::System.TimeProvider.System;
    }

    public virtual async Task<PaymentRequestResult> RequestAsync(
        PaymentProviderContext context,
        CancellationToken cancellationToken = default)
    {
        var currency = NormalizeCurrency(context.CurrencyCode);
        var separator = context.CallbackUrl.Contains('?', StringComparison.Ordinal) ? '&' : '?';
        var response = await SendAsync<StripeCheckoutSession>(
            HttpMethod.Post,
            "checkout/sessions",
            new Dictionary<string, string>
            {
                ["mode"] = "payment",
                ["success_url"] = $"{context.CallbackUrl}{separator}session_id={{CHECKOUT_SESSION_ID}}",
                ["cancel_url"] = $"{context.CallbackUrl}{separator}stripe_status=cancelled",
                ["client_reference_id"] = context.PaymentRequestId.ToString("N"),
                ["metadata[payment_request_id]"] = context.PaymentRequestId.ToString("N"),
                ["metadata[tracking_number]"] = context.TrackingNumber.ToString(CultureInfo.InvariantCulture),
                ["line_items[0][quantity]"] = "1",
                ["line_items[0][price_data][currency]"] = currency.ToLowerInvariant(),
                ["line_items[0][price_data][unit_amount]"] = ToMinorUnits(context.Amount, currency).ToString(CultureInfo.InvariantCulture),
                ["line_items[0][price_data][product_data][name]"] = $"Payment {context.TrackingNumber}"
            },
            context.Parameters,
            cancellationToken,
            $"sufifinance-payment-{context.PaymentRequestId:N}");

        if (!response.Succeeded || string.IsNullOrWhiteSpace(response.Value?.Id) ||
            !Uri.TryCreate(response.Value.Url, UriKind.Absolute, out _))
        {
            return new(false, null, null, response.RawCode, "Payments:Provider:Stripe:RequestFailed");
        }

        return new(
            true,
            response.Value.Id,
            GatewayTransport.Redirect(response.Value.Url!),
            response.RawCode,
            "Payments:Provider:Stripe:Ready");
    }

    public virtual async Task<PaymentVerifyResult> VerifyAsync(
        PaymentCallbackContext context,
        CancellationToken cancellationToken = default)
    {
        context.CallbackValues.TryGetValue("stripe_status", out var callbackStatus);
        if (string.Equals(callbackStatus, "cancelled", StringComparison.OrdinalIgnoreCase))
        {
            return new(false, null, null, "CANCELLED", "Payments:Provider:Stripe:Cancelled");
        }

        context.CallbackValues.TryGetValue("session_id", out var sessionId);
        if (string.IsNullOrWhiteSpace(context.GatewayReference) ||
            !string.Equals(sessionId, context.GatewayReference, StringComparison.Ordinal))
        {
            return new(false, null, null, "SESSION_MISMATCH", "Payments:Provider:Stripe:SessionMismatch");
        }

        var response = await GetSessionAsync(sessionId, context.Parameters, cancellationToken);
        if (!response.Succeeded || response.Value == null)
        {
            return new(false, null, null, response.RawCode, "Payments:Provider:Stripe:VerificationFailed");
        }

        var currency = NormalizeCurrency(context.CurrencyCode);
        var succeeded = string.Equals(response.Value.PaymentStatus, "paid", StringComparison.OrdinalIgnoreCase)
            && string.Equals(response.Value.Currency, currency, StringComparison.OrdinalIgnoreCase)
            && response.Value.AmountTotal == ToMinorUnits(context.Amount, currency);
        return new(
            succeeded,
            succeeded ? FromMinorUnits(response.Value.AmountTotal!.Value, currency) : null,
            succeeded ? response.Value.PaymentIntent : null,
            response.Value.PaymentStatus,
            succeeded ? "Payments:Provider:Stripe:Completed" : "Payments:Provider:Stripe:VerificationFailed");
    }

    public virtual Task<PaymentWebhookResult> VerifyWebhookAsync(
        PaymentWebhookContext context,
        CancellationToken cancellationToken = default)
    {
        var code = "INVALID_SIGNATURE";
        if (!TryGetHeader(context.Headers, "Stripe-Signature", out var signature) ||
            !TryVerifySignature(context.Body, signature, GetRequiredParameter(context.Parameters, WebhookSecretParameter), out code))
        {
            return Task.FromResult(new PaymentWebhookResult(
                false, null, null, null, null, null, code,
                "Payments:Provider:Stripe:InvalidWebhookSignature"));
        }

        StripeEvent? stripeEvent;
        try
        {
            stripeEvent = JsonSerializer.Deserialize<StripeEvent>(context.Body, JsonOptions);
        }
        catch (JsonException)
        {
            stripeEvent = null;
        }

        var session = stripeEvent?.Data?.Object;
        if (stripeEvent == null || session == null ||
            !string.Equals(stripeEvent.Type, "checkout.session.completed", StringComparison.Ordinal))
        {
            return Task.FromResult(new PaymentWebhookResult(
                false, session?.Id, null, session?.Currency, session?.PaymentIntent,
                stripeEvent?.Id, stripeEvent?.Type ?? "INVALID_JSON",
                "Payments:Provider:Stripe:UnsupportedWebhook"));
        }

        var succeeded = string.Equals(session.PaymentStatus, "paid", StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(session.Id)
            && session.AmountTotal.HasValue
            && !string.IsNullOrWhiteSpace(session.Currency);
        return Task.FromResult(new PaymentWebhookResult(
            succeeded,
            session.Id,
            succeeded ? FromMinorUnits(session.AmountTotal!.Value, session.Currency!) : null,
            session.Currency?.ToUpperInvariant(),
            session.PaymentIntent,
            stripeEvent.Id,
            stripeEvent.Type,
            succeeded ? "Payments:Provider:Stripe:Completed" : "Payments:Provider:Stripe:VerificationFailed"));
    }

    public virtual async Task<PaymentRefundResult> RefundAsync(
        PaymentRefundContext context,
        CancellationToken cancellationToken = default)
    {
        var session = await GetSessionAsync(context.GatewayReference, context.Parameters, cancellationToken);
        if (!session.Succeeded || string.IsNullOrWhiteSpace(session.Value?.PaymentIntent))
        {
            return new(false, null, null, session.RawCode, "Payments:Provider:Stripe:RefundFailed");
        }

        var currency = NormalizeCurrency(context.CurrencyCode);
        var expectedAmount = ToMinorUnits(context.Amount, currency);
        var response = await SendAsync<StripeRefund>(
            HttpMethod.Post,
            "refunds",
            new Dictionary<string, string>
            {
                ["payment_intent"] = session.Value.PaymentIntent!,
                ["amount"] = expectedAmount.ToString(CultureInfo.InvariantCulture),
                ["metadata[payment_request_id]"] = context.PaymentRequestId.ToString("N")
            },
            context.Parameters,
            cancellationToken,
            $"sufifinance-refund-{context.PaymentRequestId:N}");
        var succeeded = response.Succeeded
            && string.Equals(response.Value?.Status, "succeeded", StringComparison.OrdinalIgnoreCase)
            && response.Value.Amount == expectedAmount;
        return new(
            succeeded,
            succeeded ? FromMinorUnits(response.Value!.Amount!.Value, currency) : null,
            succeeded ? response.Value!.Id : null,
            response.Value?.Status ?? response.RawCode,
            succeeded ? "Payments:Provider:Stripe:Refunded" : "Payments:Provider:Stripe:RefundFailed");
    }

    protected virtual Task<StripeResponse<StripeCheckoutSession>> GetSessionAsync(
        string sessionId,
        IReadOnlyDictionary<string, string> parameters,
        CancellationToken cancellationToken) =>
        SendAsync<StripeCheckoutSession>(
            HttpMethod.Get,
            $"checkout/sessions/{Uri.EscapeDataString(sessionId)}",
            null,
            parameters,
            cancellationToken);

    protected virtual async Task<StripeResponse<TResponse>> SendAsync<TResponse>(
        HttpMethod method,
        string relativeUrl,
        IReadOnlyDictionary<string, string>? fields,
        IReadOnlyDictionary<string, string> parameters,
        CancellationToken cancellationToken,
        string? idempotencyKey = null)
    {
        using var request = new HttpRequestMessage(
            method,
            new Uri(new Uri(Options.ApiBaseUrl, UriKind.Absolute), relativeUrl));
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            GetRequiredParameter(parameters, SecretKeyParameter));
        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            request.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey);
        }

        if (fields != null)
        {
            request.Content = new FormUrlEncodedContent(fields);
        }

        using var response = await HttpClientFactory
            .CreateClient(StripePaymentProviderOptions.HttpClientName)
            .SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        try
        {
            var value = JsonSerializer.Deserialize<TResponse>(body, JsonOptions);
            return new(response.IsSuccessStatusCode && value != null, value, ((int)response.StatusCode).ToString(CultureInfo.InvariantCulture));
        }
        catch (JsonException)
        {
            return new(false, default, ((int)response.StatusCode).ToString(CultureInfo.InvariantCulture));
        }
    }

    protected virtual bool TryVerifySignature(string body, string header, string secret, out string rawCode)
    {
        var values = header.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var timestampText = values.FirstOrDefault(value => value.StartsWith("t=", StringComparison.Ordinal))?[2..];
        var signatures = values.Where(value => value.StartsWith("v1=", StringComparison.Ordinal)).Select(value => value[3..]).ToArray();
        if (!long.TryParse(timestampText, NumberStyles.None, CultureInfo.InvariantCulture, out var timestamp) || signatures.Length == 0)
        {
            rawCode = "MALFORMED_SIGNATURE";
            return false;
        }

        if (Math.Abs(TimeProvider.GetUtcNow().ToUnixTimeSeconds() - timestamp) > Options.WebhookSignatureToleranceSeconds)
        {
            rawCode = "STALE_SIGNATURE";
            return false;
        }

        var expected = HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(secret),
            Encoding.UTF8.GetBytes($"{timestampText}.{body}"));
        var valid = signatures.Any(signature =>
        {
            try
            {
                return CryptographicOperations.FixedTimeEquals(expected, Convert.FromHexString(signature));
            }
            catch (FormatException)
            {
                return false;
            }
        });
        rawCode = valid ? "SIGNED" : "SIGNATURE_MISMATCH";
        return valid;
    }

    protected virtual string GetRequiredParameter(IReadOnlyDictionary<string, string> parameters, string name)
    {
        var value = parameters.FirstOrDefault(item => string.Equals(item.Key, name, StringComparison.OrdinalIgnoreCase)).Value;
        return !string.IsNullOrWhiteSpace(value)
            ? value
            : throw new InvalidOperationException($"Stripe parameter '{name}' is required.");
    }

    private static string NormalizeCurrency(string currencyCode)
    {
        var normalized = currencyCode.Trim().ToUpperInvariant();
        return SupportedCurrencies.Contains(normalized, StringComparer.OrdinalIgnoreCase)
            ? normalized
            : throw new InvalidOperationException($"Stripe does not support currency '{currencyCode}'.");
    }

    private static long ToMinorUnits(decimal amount, string currencyCode)
    {
        var minorAmount = amount * (ZeroDecimalCurrencies.Contains(currencyCode) ? 1m : 100m);
        if (amount <= 0 || minorAmount != decimal.Truncate(minorAmount) || minorAmount > long.MaxValue)
        {
            throw new InvalidOperationException($"Stripe amount '{amount}' has invalid precision for currency '{currencyCode}'.");
        }

        return decimal.ToInt64(minorAmount);
    }

    private static decimal FromMinorUnits(long amount, string currencyCode) =>
        ZeroDecimalCurrencies.Contains(currencyCode) ? amount : amount / 100m;

    private static bool TryGetHeader(IReadOnlyDictionary<string, string> headers, string name, out string value)
    {
        value = headers.FirstOrDefault(item => string.Equals(item.Key, name, StringComparison.OrdinalIgnoreCase)).Value;
        return !string.IsNullOrWhiteSpace(value);
    }

    protected sealed record StripeResponse<TResponse>(bool Succeeded, TResponse? Value, string RawCode);

    protected sealed class StripeCheckoutSession
    {
        [JsonPropertyName("id")] public string? Id { get; init; }
        [JsonPropertyName("url")] public string? Url { get; init; }
        [JsonPropertyName("payment_status")] public string? PaymentStatus { get; init; }
        [JsonPropertyName("payment_intent")] public string? PaymentIntent { get; init; }
        [JsonPropertyName("amount_total")] public long? AmountTotal { get; init; }
        [JsonPropertyName("currency")] public string? Currency { get; init; }
    }

    protected sealed class StripeRefund
    {
        [JsonPropertyName("id")] public string? Id { get; init; }
        [JsonPropertyName("status")] public string? Status { get; init; }
        [JsonPropertyName("amount")] public long? Amount { get; init; }
    }

    protected sealed class StripeEvent
    {
        [JsonPropertyName("id")] public string? Id { get; init; }
        [JsonPropertyName("type")] public string? Type { get; init; }
        [JsonPropertyName("data")] public StripeEventData? Data { get; init; }
    }

    protected sealed class StripeEventData
    {
        [JsonPropertyName("object")] public StripeCheckoutSession? Object { get; init; }
    }
}
