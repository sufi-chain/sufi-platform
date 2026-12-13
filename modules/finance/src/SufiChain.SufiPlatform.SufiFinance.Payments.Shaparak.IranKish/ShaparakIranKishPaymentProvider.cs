using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.IranKish.Internal;
using SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.IranKish.Internal.Models;
using Volo.Abp.DependencyInjection;
namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.IranKish;
public class ShaparakIranKishPaymentProvider : ISufiPaymentProvider, ITransientDependency
{
    public const string ProviderKey = "Shaparak.IranKish", TerminalIdParameter = "TerminalId", AcceptorIdParameter = "AcceptorId", PassPhraseParameter = "PassPhrase", PublicKeyParameter = "PublicKey";
    protected IHttpClientFactory Factory { get; } protected IranKishPaymentProviderOptions Options { get; } public virtual string Key => ProviderKey;
    public ShaparakIranKishPaymentProvider(IHttpClientFactory factory, IOptions<IranKishPaymentProviderOptions> options) { Factory = factory; Options = options.Value; }
    public virtual async Task<PaymentRequestResult> RequestAsync(PaymentProviderContext context, CancellationToken cancellationToken = default)
    {
        var amount = IranKishProtocol.ToRials(context.Amount, context.CurrencyCode); var terminal = Required(context.Parameters, TerminalIdParameter); var source = terminal + Required(context.Parameters, PassPhraseParameter) + amount.ToString().PadLeft(12, '0') + "00"; var envelope = IranKishProtocol.Encrypt(source, Required(context.Parameters, PublicKeyParameter));
        var response = await Post<TokenRequest, TokenResponse>(Options.ApiTokenUrl, new TokenRequest { AuthenticationEnvelope = new Envelope { Data = envelope.Data, Iv = envelope.Iv }, Request = new TokenInfo { AcceptorId = Required(context.Parameters, AcceptorIdParameter), Amount = amount, PaymentId = context.TrackingNumber.ToString(), RequestId = Guid.NewGuid().ToString("N")[..20], RequestTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds(), RevertUri = context.CallbackUrl, TerminalId = terminal, CmsPreservationId = context.PaymentRequestId.ToString("N") } }, cancellationToken);
        var code = response?.ResponseCode; var token = response?.Result?.Token; return code == IranKishProtocol.SuccessCode && !string.IsNullOrWhiteSpace(token) ? new(true, token, GatewayTransport.Form(Options.PaymentPageUrl, new Dictionary<string, string> { ["tokenIdentity"] = token }), code, IranKishProtocol.Message(code)) : new(false, null, null, code, IranKishProtocol.Message(code));
    }
    public virtual async Task<PaymentVerifyResult> VerifyAsync(PaymentCallbackContext context, CancellationToken cancellationToken = default)
    {
        var code = Value(context.CallbackValues, "ResponseCode"); var token = Value(context.CallbackValues, "Token"); var amount = IranKishProtocol.ToRials(context.Amount, context.CurrencyCode);
        if (code != IranKishProtocol.SuccessCode || token != context.GatewayReference || Value(context.CallbackValues, "PaymentId") != context.TrackingNumber.ToString() || Value(context.CallbackValues, "AcceptorId") != Required(context.Parameters, AcceptorIdParameter) || !long.TryParse(Value(context.CallbackValues, "Amount"), out var callbackAmount) || callbackAmount != amount) return new(false, null, null, code ?? "CALLBACK_INVALID", IranKishProtocol.Message(code));
        var rrn = Value(context.CallbackValues, "RetrievalReferenceNumber"); var stan = Value(context.CallbackValues, "SystemTraceAuditNumber"); if (string.IsNullOrWhiteSpace(rrn) || string.IsNullOrWhiteSpace(stan)) return new(false, null, null, "CALLBACK_INVALID", "Payments:Provider:IranKish:CallbackInvalid");
        var response = await Post<VerifyRequest, VerifyResponse>(Options.ApiVerificationUrl, new VerifyRequest { TerminalId = Required(context.Parameters, TerminalIdParameter), RetrievalReferenceNumber = rrn, SystemTraceAuditNumber = stan, TokenIdentity = token }, cancellationToken); var verifyCode = response?.Result?.ResponseCode ?? response?.ResponseCode; var succeeded = verifyCode == IranKishProtocol.SuccessCode; var verified = long.TryParse(response?.Result?.Amount, out var returned) ? returned : callbackAmount;
        return new(succeeded, succeeded ? IranKishProtocol.FromRials(verified, context.CurrencyCode) : null, succeeded ? response?.Result?.RetrievalReferenceNumber ?? rrn : null, verifyCode, IranKishProtocol.Message(verifyCode));
    }
    public virtual Task<PaymentRefundResult> RefundAsync(PaymentRefundContext context, CancellationToken cancellationToken = default) => throw new SufiFinanceRefundNotSupportedException(Key);
    protected virtual async Task<TResponse?> Post<TRequest, TResponse>(string url, TRequest request, CancellationToken token) { using var response = await Factory.CreateClient(IranKishPaymentProviderOptions.HttpClientName).PostAsJsonAsync(url, request, token); var content = await response.Content.ReadAsStringAsync(token); try { return JsonSerializer.Deserialize<TResponse>(content, new JsonSerializerOptions(JsonSerializerDefaults.Web)); } catch (JsonException) { return default; } }
    protected static string Required(IReadOnlyDictionary<string, string> values, string key) => values.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value : throw new InvalidOperationException($"IranKish parameter '{key}' is required.");
    protected static string? Value(IReadOnlyDictionary<string, string> values, string key) => values.FirstOrDefault(x => string.Equals(x.Key, key, StringComparison.OrdinalIgnoreCase)).Value;
}
