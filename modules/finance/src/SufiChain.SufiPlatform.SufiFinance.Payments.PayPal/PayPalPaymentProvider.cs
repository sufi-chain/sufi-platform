using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.SufiFinance.Payments.PayPal.Internal.Models;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.PayPal;

public class PayPalPaymentProvider : ISufiPaymentProvider, ISufiPaymentWebhookProvider, ITransientDependency
{
    public const string ProviderKey = "PayPal";
    public const string ClientIdParameter = "ClientId";
    public const string ClientSecretParameter = "ClientSecret";
    public const string WebhookIdParameter = "WebhookId";
    protected IHttpClientFactory HttpClientFactory { get; }
    protected PayPalPaymentProviderOptions Options { get; }
    public virtual string Key => ProviderKey;

    public PayPalPaymentProvider(IHttpClientFactory httpClientFactory, IOptions<PayPalPaymentProviderOptions> options)
    {
        HttpClientFactory = httpClientFactory;
        Options = options.Value;
    }

    public virtual async Task<PaymentRequestResult> RequestAsync(PaymentProviderContext context, CancellationToken cancellationToken = default)
    {
        var token = await GetAccessTokenAsync(context.Environment, context.Parameters, cancellationToken);
        var separator = context.CallbackUrl.Contains('?', StringComparison.Ordinal) ? '&' : '?';
        var response = await SendAsync<PayPalOrderResponse>(context.Environment, HttpMethod.Post, "v2/checkout/orders", new
        {
            intent = "CAPTURE",
            purchase_units = new[] { new { reference_id = context.PaymentRequestId.ToString("N"), custom_id = context.TrackingNumber.ToString(CultureInfo.InvariantCulture), amount = new { currency_code = context.CurrencyCode, value = FormatAmount(context.Amount, context.CurrencyCode) } } },
            application_context = new { return_url = context.CallbackUrl, cancel_url = $"{context.CallbackUrl}{separator}cancelled=true", user_action = "PAY_NOW" }
        }, token, cancellationToken, context.PaymentRequestId.ToString("N"));
        var approvalUrl = response.Value?.Links.FirstOrDefault(x => string.Equals(x.Rel, "approve", StringComparison.OrdinalIgnoreCase))?.Href;
        return response.Succeeded && !string.IsNullOrWhiteSpace(response.Value?.Id) && !string.IsNullOrWhiteSpace(approvalUrl)
            ? new(true, response.Value.Id, GatewayTransport.Redirect(approvalUrl), response.Value.Status, "Payments:Provider:PayPal:OrderCreated")
            : new(false, null, null, response.Code, "Payments:Provider:PayPal:OrderCreationFailed");
    }

    public virtual async Task<PaymentVerifyResult> VerifyAsync(PaymentCallbackContext context, CancellationToken cancellationToken = default)
    {
        if (context.CallbackValues.TryGetValue("cancelled", out var cancelled) && string.Equals(cancelled, "true", StringComparison.OrdinalIgnoreCase))
            return new(false, null, null, "CANCELLED", "Payments:Provider:PayPal:Cancelled");
        context.CallbackValues.TryGetValue("token", out var callbackOrderId);
        if (string.IsNullOrWhiteSpace(context.GatewayReference) || !string.Equals(callbackOrderId, context.GatewayReference, StringComparison.Ordinal))
            return new(false, null, null, "ORDER_MISMATCH", "Payments:Provider:PayPal:OrderMismatch");
        var token = await GetAccessTokenAsync(context.Environment, context.Parameters, cancellationToken);
        var response = await SendAsync<PayPalOrderResponse>(context.Environment, HttpMethod.Post, $"v2/checkout/orders/{Uri.EscapeDataString(context.GatewayReference)}/capture", new { }, token, cancellationToken, context.PaymentRequestId.ToString("N"));
        var capture = response.Value?.PurchaseUnits.SelectMany(x => x.Payments?.Captures ?? []).FirstOrDefault();
        decimal amount = 0;
        var succeeded = response.Succeeded && string.Equals(response.Value?.Status, "COMPLETED", StringComparison.OrdinalIgnoreCase) && string.Equals(capture?.Status, "COMPLETED", StringComparison.OrdinalIgnoreCase) && TryAmount(capture?.Amount, context.CurrencyCode, out amount);
        return new(succeeded, succeeded ? amount : null, succeeded ? capture?.Id : null, response.Value?.Status ?? response.Code, succeeded ? "Payments:Provider:PayPal:Captured" : "Payments:Provider:PayPal:CaptureFailed");
    }

    public virtual async Task<PaymentWebhookResult> VerifyWebhookAsync(PaymentWebhookContext context, CancellationToken cancellationToken = default)
    {
        if (!Header(context.Headers, "PAYPAL-AUTH-ALGO", out var algo) || !Header(context.Headers, "PAYPAL-CERT-URL", out var cert) || !Header(context.Headers, "PAYPAL-TRANSMISSION-ID", out var transmissionId) || !Header(context.Headers, "PAYPAL-TRANSMISSION-SIG", out var signature) || !Header(context.Headers, "PAYPAL-TRANSMISSION-TIME", out var transmissionTime))
            return Failure("MISSING_HEADERS", "Payments:Provider:PayPal:WebhookHeadersMissing");
        JsonElement webhookJson;
        PayPalWebhookEvent? webhook;
        try
        {
            using var document = JsonDocument.Parse(context.Body);
            webhookJson = document.RootElement.Clone();
            webhook = webhookJson.Deserialize<PayPalWebhookEvent>();
        }
        catch (JsonException)
        {
            return Failure("INVALID_JSON", "Payments:Provider:PayPal:WebhookInvalid");
        }
        var token = await GetAccessTokenAsync(context.Environment, context.Parameters, cancellationToken);
        var verification = await SendAsync<PayPalWebhookVerificationResponse>(context.Environment, HttpMethod.Post, "v1/notifications/verify-webhook-signature", new { auth_algo = algo, cert_url = cert, transmission_id = transmissionId, transmission_sig = signature, transmission_time = transmissionTime, webhook_id = Required(context.Parameters, WebhookIdParameter), webhook_event = webhookJson }, token, cancellationToken);
        if (!verification.Succeeded || !string.Equals(verification.Value?.VerificationStatus, "SUCCESS", StringComparison.OrdinalIgnoreCase))
            return Failure(verification.Value?.VerificationStatus ?? verification.Code ?? "VERIFICATION_FAILED", "Payments:Provider:PayPal:WebhookSignatureInvalid", webhook?.Id);
        if (webhook == null) return Failure("INVALID_EVENT", "Payments:Provider:PayPal:WebhookInvalid");
        if (string.Equals(webhook.EventType, "PAYMENT.CAPTURE.COMPLETED", StringComparison.OrdinalIgnoreCase))
        {
            var orderId = Nested(webhook.Resource, "supplementary_data", "related_ids", "order_id");
            var amountText = Nested(webhook.Resource, "amount", "value");
            var valid = decimal.TryParse(amountText, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount);
            return new(!string.IsNullOrWhiteSpace(orderId) && valid, orderId, valid ? amount : null, Nested(webhook.Resource, "amount", "currency_code"), String(webhook.Resource, "id"), webhook.Id, valid ? "COMPLETED" : "INVALID_AMOUNT", valid ? "Payments:Provider:PayPal:Captured" : "Payments:Provider:PayPal:WebhookInvalid");
        }
        if (string.Equals(webhook.EventType, "CHECKOUT.ORDER.APPROVED", StringComparison.OrdinalIgnoreCase))
        {
            var orderId = String(webhook.Resource, "id");
            if (string.IsNullOrWhiteSpace(orderId)) return Failure("ORDER_ID_MISSING", "Payments:Provider:PayPal:WebhookInvalid", webhook.Id);
            var response = await SendAsync<PayPalOrderResponse>(context.Environment, HttpMethod.Post, $"v2/checkout/orders/{Uri.EscapeDataString(orderId)}/capture", new { }, token, cancellationToken, $"webhook-{webhook.Id}");
            var capture = response.Value?.PurchaseUnits.SelectMany(x => x.Payments?.Captures ?? []).FirstOrDefault();
            if (!response.Succeeded || !string.Equals(response.Value?.Status, "COMPLETED", StringComparison.OrdinalIgnoreCase) || !TryAmount(capture?.Amount, null, out var amount))
                return Failure(response.Value?.Status ?? response.Code ?? "CAPTURE_FAILED", "Payments:Provider:PayPal:CaptureFailed", webhook.Id, orderId);
            return new(true, orderId, amount, capture?.Amount?.CurrencyCode, capture?.Id, webhook.Id, "COMPLETED", "Payments:Provider:PayPal:Captured");
        }
        return Failure(webhook.EventType ?? "UNSUPPORTED_EVENT", "Payments:Provider:PayPal:WebhookEventIgnored", webhook.Id);
    }

    public virtual async Task<PaymentRefundResult> RefundAsync(PaymentRefundContext context, CancellationToken cancellationToken = default)
    {
        var token = await GetAccessTokenAsync(context.Environment, context.Parameters, cancellationToken);
        var order = await SendAsync<PayPalOrderResponse>(context.Environment, HttpMethod.Get, $"v2/checkout/orders/{Uri.EscapeDataString(context.GatewayReference)}", null, token, cancellationToken);
        var captureId = order.Value?.PurchaseUnits.SelectMany(x => x.Payments?.Captures ?? []).FirstOrDefault(x => string.Equals(x.Status, "COMPLETED", StringComparison.OrdinalIgnoreCase))?.Id;
        if (!order.Succeeded || string.IsNullOrWhiteSpace(captureId)) return new(false, null, null, order.Code ?? "CAPTURE_NOT_FOUND", "Payments:Provider:PayPal:RefundFailed");
        var refund = await SendAsync<PayPalCapture>(context.Environment, HttpMethod.Post, $"v2/payments/captures/{Uri.EscapeDataString(captureId)}/refund", new { amount = new { currency_code = context.CurrencyCode, value = FormatAmount(context.Amount, context.CurrencyCode) } }, token, cancellationToken, context.PaymentRequestId.ToString("N"));
        decimal amount = 0;
        var succeeded = refund.Succeeded && string.Equals(refund.Value?.Status, "COMPLETED", StringComparison.OrdinalIgnoreCase) && TryAmount(refund.Value?.Amount, context.CurrencyCode, out amount);
        return new(succeeded, succeeded ? amount : null, succeeded ? refund.Value?.Id : null, refund.Value?.Status ?? refund.Code, succeeded ? "Payments:Provider:PayPal:Refunded" : "Payments:Provider:PayPal:RefundFailed");
    }

    protected virtual async Task<string> GetAccessTokenAsync(GatewayEnvironment environment, IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Url(environment, "v1/oauth2/token")) { Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["grant_type"] = "client_credentials" }) };
        request.Headers.Authorization = new("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{Required(parameters, ClientIdParameter)}:{Required(parameters, ClientSecretParameter)}")));
        using var response = await HttpClientFactory.CreateClient(PayPalPaymentProviderOptions.HttpClientName).SendAsync(request, cancellationToken);
        var model = await ReadAsync<PayPalAccessTokenResponse>(response, cancellationToken);
        return response.IsSuccessStatusCode && !string.IsNullOrWhiteSpace(model?.AccessToken) ? model.AccessToken : throw new InvalidOperationException("PayPal OAuth token acquisition failed.");
    }

    private async Task<Response<T>> SendAsync<T>(GatewayEnvironment environment, HttpMethod method, string path, object? body, string token, CancellationToken cancellationToken, string? idempotencyKey = null)
    {
        using var request = new HttpRequestMessage(method, Url(environment, path));
        request.Headers.Authorization = new("Bearer", token);
        request.Headers.Accept.Add(new("application/json"));
        if (!string.IsNullOrWhiteSpace(idempotencyKey)) request.Headers.TryAddWithoutValidation("PayPal-Request-Id", idempotencyKey);
        if (body != null) request.Content = JsonContent.Create(body);
        using var response = await HttpClientFactory.CreateClient(PayPalPaymentProviderOptions.HttpClientName).SendAsync(request, cancellationToken);
        return new(response.IsSuccessStatusCode, await ReadAsync<T>(response, cancellationToken), ((int)response.StatusCode).ToString(CultureInfo.InvariantCulture));
    }

    private static async Task<T?> ReadAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        try { return string.IsNullOrWhiteSpace(content) ? default : JsonSerializer.Deserialize<T>(content); }
        catch (JsonException) { return default; }
    }

    private string Url(GatewayEnvironment environment, string path) => $"{(environment == GatewayEnvironment.Sandbox ? Options.SandboxApiBaseUrl : Options.ApiBaseUrl).TrimEnd('/')}/{path.TrimStart('/')}";
    private static string FormatAmount(decimal amount, string currency) => amount.ToString(string.Equals(currency, "JPY", StringComparison.OrdinalIgnoreCase) ? "0" : "0.00", CultureInfo.InvariantCulture);
    private static bool TryAmount(PayPalMoney? money, string? currency, out decimal amount) { amount = default; return money != null && (currency == null || string.Equals(money.CurrencyCode, currency, StringComparison.OrdinalIgnoreCase)) && decimal.TryParse(money.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out amount); }
    private static bool Header(IReadOnlyDictionary<string, string> headers, string name, out string value) { var pair = headers.FirstOrDefault(x => string.Equals(x.Key, name, StringComparison.OrdinalIgnoreCase)); value = pair.Value; return !string.IsNullOrWhiteSpace(value); }
    private static string? String(JsonElement element, string name) => element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
    private static string? Nested(JsonElement element, params string[] path) { var current = element; foreach (var name in path) if (current.ValueKind != JsonValueKind.Object || !current.TryGetProperty(name, out current)) return null; return current.ValueKind == JsonValueKind.String ? current.GetString() : null; }
    private static string Required(IReadOnlyDictionary<string, string> parameters, string name) => parameters.TryGetValue(name, out var value) && !string.IsNullOrWhiteSpace(value) ? value : throw new InvalidOperationException($"PayPal parameter '{name}' is required.");
    private static PaymentWebhookResult Failure(string code, string message, string? eventId = null, string? gatewayReference = null) => new(false, gatewayReference, null, null, null, eventId, code, message);
    private sealed record Response<T>(bool Succeeded, T? Value, string? Code);
}
