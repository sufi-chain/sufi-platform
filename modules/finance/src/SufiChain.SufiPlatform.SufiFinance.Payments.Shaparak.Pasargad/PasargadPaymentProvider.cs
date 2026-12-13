using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.Pasargad.Internal;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.Pasargad;

public class PasargadPaymentProvider : ISufiPaymentProvider, ITransientDependency
{
    public const string ProviderKey = "Shaparak.Pasargad";
    public const string UsernameParameter = "Username";
    public const string PasswordParameter = "Password";
    public const string TerminalNumberParameter = "TerminalNumber";
    public const string DescriptionParameter = "Description";
    protected IHttpClientFactory HttpClientFactory { get; }
    protected PasargadPaymentProviderOptions Options { get; }
    public virtual string Key => ProviderKey;

    public PasargadPaymentProvider(IHttpClientFactory httpClientFactory, IOptions<PasargadPaymentProviderOptions> options)
    {
        HttpClientFactory = httpClientFactory;
        Options = options.Value;
    }

    public virtual async Task<PaymentRequestResult> RequestAsync(PaymentProviderContext context, CancellationToken cancellationToken = default)
    {
        var token = await GetTokenAsync(context.Parameters, context.Environment, cancellationToken);
        if (token.ResultCode != 0 || string.IsNullOrWhiteSpace(token.Token))
            return new(false, null, null, token.ResultCode.ToString(), PasargadProtocol.MessageKey(token.ResultCode));

        var response = await PostAsync<PurchaseResponse>(
            context.Environment, Options.PurchasePath,
            new
            {
                ServiceCode = 8,
                ServiceType = "PURCHASE",
                TerminalNumber = Required(context.Parameters, TerminalNumberParameter),
                Invoice = context.TrackingNumber.ToString(),
                InvoiceDate = DateTimeOffset.UtcNow.ToString("yyyy/MM/dd HH:mm:ss"),
                Amount = PasargadProtocol.ToRials(context.Amount, context.CurrencyCode),
                CallbackApi = context.CallbackUrl,
                Description = Optional(context.Parameters, DescriptionParameter)
            }, token.Token, cancellationToken);

        if (response.ResultCode != 0 || response.Data is null || string.IsNullOrWhiteSpace(response.Data.UrlId) || string.IsNullOrWhiteSpace(response.Data.Url))
            return new(false, null, null, response.ResultCode.ToString(), PasargadProtocol.MessageKey(response.ResultCode));
        return new(true, response.Data.UrlId, GatewayTransport.Redirect(response.Data.Url), "0", PasargadProtocol.MessageKey(0));
    }

    public virtual async Task<PaymentVerifyResult> VerifyAsync(PaymentCallbackContext context, CancellationToken cancellationToken = default)
    {
        context.CallbackValues.TryGetValue("status", out var status);
        context.CallbackValues.TryGetValue("invoiceId", out var invoice);
        context.CallbackValues.TryGetValue("referenceNumber", out var referenceNumber);
        if (!string.Equals(status, "success", StringComparison.OrdinalIgnoreCase))
            return new(false, null, null, status, "Payments:Provider:Pasargad:CallbackRejected");
        if (!string.Equals(invoice, context.TrackingNumber.ToString(), StringComparison.Ordinal))
            return new(false, null, null, "INVOICE_MISMATCH", "Payments:Provider:Pasargad:InvoiceMismatch");
        if (string.IsNullOrWhiteSpace(context.GatewayReference))
            return new(false, null, null, "URL_ID_MISSING", "Payments:Provider:Pasargad:UrlIdMissing");

        var token = await GetTokenAsync(context.Parameters, context.Environment, cancellationToken);
        if (token.ResultCode != 0 || string.IsNullOrWhiteSpace(token.Token))
            return new(false, null, null, token.ResultCode.ToString(), PasargadProtocol.MessageKey(token.ResultCode));
        var result = await PostAsync<BasicResponse>(context.Environment, Options.VerificationPath,
            new { Invoice = context.TrackingNumber.ToString(), UrlId = context.GatewayReference }, token.Token, cancellationToken);
        return new(result.ResultCode == 0, result.ResultCode == 0 ? context.Amount : null,
            result.ResultCode == 0 ? referenceNumber : null, result.ResultCode.ToString(), PasargadProtocol.MessageKey(result.ResultCode));
    }

    public virtual async Task<PaymentRefundResult> RefundAsync(PaymentRefundContext context, CancellationToken cancellationToken = default)
    {
        var token = await GetTokenAsync(context.Parameters, context.Environment, cancellationToken);
        if (token.ResultCode != 0 || string.IsNullOrWhiteSpace(token.Token))
            return new(false, null, null, token.ResultCode.ToString(), PasargadProtocol.MessageKey(token.ResultCode));
        var result = await PostAsync<RefundResponse>(context.Environment, Options.RefundPath,
            new { Invoice = context.TrackingNumber.ToString(), UrlId = context.GatewayReference }, token.Token, cancellationToken);
        return new(result.IsSuccess, result.IsSuccess ? context.Amount : null, null,
            result.IsSuccess ? "0" : "REFUND_FAILED",
            result.IsSuccess ? PasargadProtocol.MessageKey(0) : "Payments:Provider:Pasargad:RefundFailed");
    }

    protected virtual Task<TokenResponse> GetTokenAsync(IReadOnlyDictionary<string, string> parameters, GatewayEnvironment environment, CancellationToken cancellationToken)
        => PostAsync<TokenResponse>(environment, Options.TokenPath,
            new { Username = Required(parameters, UsernameParameter), Password = Required(parameters, PasswordParameter) }, null, cancellationToken);

    protected virtual async Task<T> PostAsync<T>(GatewayEnvironment environment, string path, object body, string? token, CancellationToken cancellationToken) where T : new()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri(environment == GatewayEnvironment.Sandbox ? Options.SandboxApiBaseUrl : Options.ApiBaseUrl), path))
        { Content = JsonContent.Create(body) };
        if (!string.IsNullOrWhiteSpace(token)) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await HttpClientFactory.CreateClient(PasargadPaymentProviderOptions.HttpClientName).SendAsync(request, cancellationToken);
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        try { return JsonSerializer.Deserialize<T>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web)) ?? new T(); }
        catch (JsonException) { return new T(); }
    }

    protected static string Required(IReadOnlyDictionary<string, string> values, string key)
        => values.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value : throw new InvalidOperationException($"Pasargad parameter '{key}' is required.");
    protected static string? Optional(IReadOnlyDictionary<string, string> values, string key) => values.TryGetValue(key, out var value) ? value : null;

    protected sealed class TokenResponse { public int ResultCode { get; init; } = -1; public string? Token { get; init; } }
    protected class BasicResponse { public int ResultCode { get; init; } = -1; }
    protected sealed class PurchaseResponse : BasicResponse { public PurchaseData? Data { get; init; } }
    protected sealed class PurchaseData { public string? UrlId { get; init; } public string? Url { get; init; } }
    protected sealed class RefundResponse { public bool IsSuccess { get; init; } }
}
