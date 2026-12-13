using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.Mellat.Internal;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.Mellat;

public class ShaparakMellatPaymentProvider : ISufiPaymentProvider, ITransientDependency
{
    public const string ProviderKey = "Shaparak.Mellat";
    public const string TerminalIdParameter = "TerminalId";
    public const string UserNameParameter = "UserName";
    public const string UserPasswordParameter = "UserPassword";
    public const string PayerIdParameter = "PayerId";
    public const string AdditionalDataParameter = "AdditionalData";

    protected IHttpClientFactory HttpClientFactory { get; }
    protected MellatPaymentProviderOptions Options { get; }
    public virtual string Key => ProviderKey;

    public ShaparakMellatPaymentProvider(IHttpClientFactory httpClientFactory, IOptions<MellatPaymentProviderOptions> options)
    {
        HttpClientFactory = httpClientFactory;
        Options = options.Value;
    }

    public virtual async Task<PaymentRequestResult> RequestAsync(PaymentProviderContext context,
        CancellationToken cancellationToken = default)
    {
        var response = await PostSoapAsync(MellatProtocol.CreateRequest(
            GetTerminalId(context.Parameters),
            GetRequired(context.Parameters, UserNameParameter),
            GetRequired(context.Parameters, UserPasswordParameter),
            context.TrackingNumber,
            MellatProtocol.ToRials(context.Amount, context.CurrencyCode),
            context.CallbackUrl,
            DateTime.Now,
            GetOptional(context.Parameters, PayerIdParameter) ?? "0",
            GetOptional(context.Parameters, AdditionalDataParameter)), cancellationToken);
        var result = MellatProtocol.ParseReturn(response);
        var parts = result.Split(',', 2);
        var code = parts.FirstOrDefault() ?? string.Empty;
        var reference = parts.Length == 2 ? parts[1] : null;

        return code == MellatProtocol.SuccessCode && !string.IsNullOrWhiteSpace(reference)
            ? new PaymentRequestResult(true, reference,
                GatewayTransport.Form(Options.PaymentPageUrl, new Dictionary<string, string> { ["RefId"] = reference }),
                code, MellatProtocol.MessageKey(code))
            : new PaymentRequestResult(false, null, null, code, MellatProtocol.MessageKey(code));
    }

    public virtual async Task<PaymentVerifyResult> VerifyAsync(PaymentCallbackContext context,
        CancellationToken cancellationToken = default)
    {
        var callbackCode = Value(context.CallbackValues, "ResCode");
        var callbackReference = Value(context.CallbackValues, "RefId");
        var saleReference = Value(context.CallbackValues, "SaleReferenceId");
        if (callbackCode != MellatProtocol.SuccessCode)
        {
            return FailedVerify(callbackCode);
        }

        if (string.IsNullOrWhiteSpace(context.GatewayReference) ||
            !string.Equals(context.GatewayReference, callbackReference, StringComparison.Ordinal) ||
            string.IsNullOrWhiteSpace(saleReference))
        {
            return FailedVerify("CALLBACK_MISMATCH");
        }

        var terminalId = GetTerminalId(context.Parameters);
        var userName = GetRequired(context.Parameters, UserNameParameter);
        var password = GetRequired(context.Parameters, UserPasswordParameter);
        var verifyCode = MellatProtocol.ParseReturn(await PostSoapAsync(
            MellatProtocol.CreateTransactionRequest("bpVerifyRequest", terminalId, userName, password,
                context.TrackingNumber, saleReference), cancellationToken));
        if (verifyCode != MellatProtocol.SuccessCode)
        {
            return FailedVerify(verifyCode);
        }

        var settleCode = MellatProtocol.ParseReturn(await PostSoapAsync(
            MellatProtocol.CreateTransactionRequest("bpSettleRequest", terminalId, userName, password,
                context.TrackingNumber, saleReference), cancellationToken));
        var succeeded = settleCode is "0" or "45";
        return new PaymentVerifyResult(succeeded,
            succeeded ? MellatProtocol.FromRials(MellatProtocol.ToRials(context.Amount, context.CurrencyCode), context.CurrencyCode) : null,
            succeeded ? saleReference : null, settleCode, MellatProtocol.MessageKey(settleCode));
    }

    public virtual async Task<PaymentRefundResult> RefundAsync(PaymentRefundContext context,
        CancellationToken cancellationToken = default)
    {
        var code = MellatProtocol.ParseReturn(await PostSoapAsync(
            MellatProtocol.CreateTransactionRequest("bpReversalRequest",
                GetTerminalId(context.Parameters),
                GetRequired(context.Parameters, UserNameParameter),
                GetRequired(context.Parameters, UserPasswordParameter),
                context.TrackingNumber, context.GatewayReference), cancellationToken));
        return new PaymentRefundResult(code == MellatProtocol.SuccessCode,
            code == MellatProtocol.SuccessCode ? context.Amount : null,
            code == MellatProtocol.SuccessCode ? context.GatewayReference : null,
            code, MellatProtocol.MessageKey(code));
    }

    protected virtual async Task<string> PostSoapAsync(string body, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Options.ApiUrl)
        {
            Content = new StringContent(body, Encoding.UTF8, "text/xml")
        };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/xml"));
        using var response = await HttpClientFactory.CreateClient(MellatPaymentProviderOptions.HttpClientName)
            .SendAsync(request, cancellationToken);
        return await response.Content.ReadAsStringAsync(cancellationToken);
    }

    protected virtual PaymentVerifyResult FailedVerify(string? code) =>
        new(false, null, null, code, MellatProtocol.MessageKey(code ?? "UNKNOWN"));

    protected static string GetRequired(IReadOnlyDictionary<string, string> parameters, string key) =>
        parameters.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value
            : throw new InvalidOperationException($"Mellat parameter '{key}' is required.");

    protected static string? GetOptional(IReadOnlyDictionary<string, string> parameters, string key) =>
        parameters.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value : null;

    protected static long GetTerminalId(IReadOnlyDictionary<string, string> parameters) =>
        long.TryParse(GetRequired(parameters, TerminalIdParameter), out var terminalId) && terminalId > 0
            ? terminalId
            : throw new InvalidOperationException("Mellat TerminalId must be a positive integer.");

    protected static string? Value(IReadOnlyDictionary<string, string> values, string key) =>
        values.TryGetValue(key, out var value) ? value : null;
}
