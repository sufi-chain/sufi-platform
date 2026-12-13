using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.Saman.Internal;
using SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.Saman.Internal.Models;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.Saman;

public class ShaparakSamanPaymentProvider : ISufiPaymentProvider, ITransientDependency
{
    public const string ProviderKey = "Shaparak.Saman";
    public const string TerminalIdParameter = "TerminalId";
    public const string CellNumberParameter = "CellNumber";

    protected IHttpClientFactory HttpClientFactory { get; }
    protected SamanPaymentProviderOptions Options { get; }
    public virtual string Key => ProviderKey;

    public ShaparakSamanPaymentProvider(IHttpClientFactory httpClientFactory, IOptions<SamanPaymentProviderOptions> options)
    {
        HttpClientFactory = httpClientFactory;
        Options = options.Value;
    }

    public virtual async Task<PaymentRequestResult> RequestAsync(PaymentProviderContext context, CancellationToken cancellationToken = default)
    {
        var response = await PostAsync<TokenRequest, TokenResponse>(Options.ApiTokenUrl, new TokenRequest
        {
            TerminalId = Required(context.Parameters, TerminalIdParameter),
            Amount = SamanProtocol.ToRials(context.Amount, context.CurrencyCode),
            ResNum = context.TrackingNumber.ToString(),
            RedirectUrl = context.CallbackUrl,
            CellNumber = Optional(context.Parameters, CellNumberParameter)
        }, cancellationToken);
        var succeeded = response?.Status == 1 && !string.IsNullOrWhiteSpace(response.Token);
        return new PaymentRequestResult(succeeded, succeeded ? response!.Token : null,
            succeeded ? GatewayTransport.Form(Options.PaymentPageUrl,
                new Dictionary<string, string> { ["Token"] = response!.Token!, ["GetMethod"] = "false" }) : null,
            succeeded ? "1" : response?.ErrorCode, SamanProtocol.MessageKey(succeeded ? "1" : response?.ErrorCode));
    }

    public virtual async Task<PaymentVerifyResult> VerifyAsync(PaymentCallbackContext context, CancellationToken cancellationToken = default)
    {
        var status = Value(context.CallbackValues, "Status");
        var terminal = Value(context.CallbackValues, "TerminalId");
        var reference = Value(context.CallbackValues, "RefNum");
        var tracking = Value(context.CallbackValues, "ResNum");
        var amount = Value(context.CallbackValues, "Amount");
        var expectedTerminal = Required(context.Parameters, TerminalIdParameter);
        var expectedRials = SamanProtocol.ToRials(context.Amount, context.CurrencyCode);
        if (status != "2" || terminal != expectedTerminal || tracking != context.TrackingNumber.ToString() ||
            amount != expectedRials.ToString() || string.IsNullOrWhiteSpace(reference))
        {
            return new PaymentVerifyResult(false, null, null, status, SamanProtocol.MessageKey("CALLBACK_MISMATCH"));
        }

        var response = await PostAsync<TransactionRequest, TransactionResponse>(Options.ApiVerificationUrl,
            new TransactionRequest { RefNum = reference, TerminalNumber = expectedTerminal }, cancellationToken);
        var detail = response?.TransactionDetail;
        var succeeded = response?.ResultCode == 0 && detail is not null &&
                        detail.TerminalNumber.ToString() == expectedTerminal &&
                        detail.AffectiveAmount == expectedRials &&
                        detail.RefNum == reference;
        return new PaymentVerifyResult(succeeded,
            succeeded ? SamanProtocol.FromRials(detail!.AffectiveAmount, context.CurrencyCode) : null,
            succeeded ? detail!.Rrn : null, response?.ResultCode.ToString(),
            SamanProtocol.MessageKey(response?.ResultCode.ToString()));
    }

    public virtual async Task<PaymentRefundResult> RefundAsync(PaymentRefundContext context, CancellationToken cancellationToken = default)
    {
        var response = await PostAsync<TransactionRequest, TransactionResponse>(Options.ApiReverseUrl,
            new TransactionRequest
            {
                RefNum = context.GatewayReference,
                TerminalNumber = Required(context.Parameters, TerminalIdParameter)
            }, cancellationToken);
        var succeeded = response?.Success == true && response.ResultCode == 0;
        return new PaymentRefundResult(succeeded, succeeded ? context.Amount : null,
            succeeded ? context.GatewayReference : null, response?.ResultCode.ToString(),
            SamanProtocol.MessageKey(response?.ResultCode.ToString()));
    }

    protected virtual async Task<TResponse?> PostAsync<TRequest, TResponse>(string url, TRequest model,
        CancellationToken cancellationToken)
    {
        using var response = await HttpClientFactory.CreateClient(SamanPaymentProviderOptions.HttpClientName)
            .PostAsJsonAsync(url, model, cancellationToken);
        return await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken);
    }

    protected static string Required(IReadOnlyDictionary<string, string> parameters, string key) =>
        parameters.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value
            : throw new InvalidOperationException($"Saman parameter '{key}' is required.");
    protected static string? Optional(IReadOnlyDictionary<string, string> parameters, string key) =>
        parameters.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value : null;
    protected static string? Value(IReadOnlyDictionary<string, string> values, string key) =>
        values.TryGetValue(key, out var value) ? value : null;
}
