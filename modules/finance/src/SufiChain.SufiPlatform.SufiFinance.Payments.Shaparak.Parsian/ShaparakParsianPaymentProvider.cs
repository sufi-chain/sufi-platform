using System.Text;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.Parsian.Internal;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.Parsian;

public class ShaparakParsianPaymentProvider : ISufiPaymentProvider, ITransientDependency
{
    public const string ProviderKey = "Shaparak.Parsian";
    public const string LoginAccountParameter = "LoginAccount";
    public const string AdditionalDataParameter = "AdditionalData";
    public const string OriginatorParameter = "Originator";
    protected IHttpClientFactory HttpClientFactory { get; }
    protected ParsianPaymentProviderOptions Options { get; }
    public virtual string Key => ProviderKey;

    public ShaparakParsianPaymentProvider(IHttpClientFactory httpClientFactory, IOptions<ParsianPaymentProviderOptions> options)
    {
        HttpClientFactory = httpClientFactory;
        Options = options.Value;
    }

    public virtual async Task<PaymentRequestResult> RequestAsync(PaymentProviderContext context, CancellationToken cancellationToken = default)
    {
        var response = await PostSoapAsync(Options.ApiRequestUrl, ParsianProtocol.Sale(
            Required(context.Parameters, LoginAccountParameter),
            ParsianProtocol.ToRials(context.Amount, context.CurrencyCode), context.TrackingNumber, context.CallbackUrl,
            Optional(context.Parameters, AdditionalDataParameter), Optional(context.Parameters, OriginatorParameter)), cancellationToken);
        var status = ParsianProtocol.Value(response, "Status");
        var token = ParsianProtocol.Value(response, "Token");
        var succeeded = status == "0" && !string.IsNullOrWhiteSpace(token);
        return new PaymentRequestResult(succeeded, succeeded ? token : null,
            succeeded ? GatewayTransport.Redirect($"{Options.PaymentPageUrl}?Token={Uri.EscapeDataString(token!)}") : null,
            status, ParsianProtocol.MessageKey(status));
    }

    public virtual async Task<PaymentVerifyResult> VerifyAsync(PaymentCallbackContext context, CancellationToken cancellationToken = default)
    {
        var status = Value(context.CallbackValues, "status");
        var token = Value(context.CallbackValues, "token");
        var orderId = Value(context.CallbackValues, "orderId");
        var amount = Value(context.CallbackValues, "amount");
        var rials = ParsianProtocol.ToRials(context.Amount, context.CurrencyCode);
        if (status != "0" || token != context.GatewayReference || orderId != context.TrackingNumber.ToString() ||
            amount != rials.ToString())
        {
            return new PaymentVerifyResult(false, null, null, status, ParsianProtocol.MessageKey("CALLBACK_MISMATCH"));
        }
        var response = await PostSoapAsync(Options.ApiVerificationUrl,
            ParsianProtocol.Confirm(Required(context.Parameters, LoginAccountParameter), token!), cancellationToken);
        var verifyStatus = ParsianProtocol.Value(response, "Status");
        var rrn = ParsianProtocol.Value(response, "RRN");
        var succeeded = verifyStatus == "0" && !string.IsNullOrWhiteSpace(rrn);
        return new PaymentVerifyResult(succeeded, succeeded ? ParsianProtocol.FromRials(rials, context.CurrencyCode) : null,
            succeeded ? rrn : null, verifyStatus, ParsianProtocol.MessageKey(verifyStatus));
    }

    public virtual async Task<PaymentRefundResult> RefundAsync(PaymentRefundContext context, CancellationToken cancellationToken = default)
    {
        var response = await PostSoapAsync(Options.ApiRefundUrl,
            ParsianProtocol.Reverse(Required(context.Parameters, LoginAccountParameter), context.GatewayReference), cancellationToken);
        var status = ParsianProtocol.Value(response, "Status");
        var token = ParsianProtocol.Value(response, "Token");
        var succeeded = status == "0";
        return new PaymentRefundResult(succeeded, succeeded ? context.Amount : null,
            succeeded ? token ?? context.GatewayReference : null, status, ParsianProtocol.MessageKey(status));
    }

    protected virtual async Task<string> PostSoapAsync(string url, string body, CancellationToken cancellationToken)
    {
        using var response = await HttpClientFactory.CreateClient(ParsianPaymentProviderOptions.HttpClientName)
            .PostAsync(url, new StringContent(body, Encoding.UTF8, "text/xml"), cancellationToken);
        return await response.Content.ReadAsStringAsync(cancellationToken);
    }
    protected static string Required(IReadOnlyDictionary<string, string> parameters, string key) =>
        parameters.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value :
            throw new InvalidOperationException($"Parsian parameter '{key}' is required.");
    protected static string? Optional(IReadOnlyDictionary<string, string> parameters, string key) =>
        parameters.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value : null;
    protected static string? Value(IReadOnlyDictionary<string, string> values, string key) =>
        values.TryGetValue(key, out var value) ? value :
        values.FirstOrDefault(item => string.Equals(item.Key, key, StringComparison.OrdinalIgnoreCase)).Value;
}
