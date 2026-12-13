using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.Melli;

public class MelliPaymentProvider : ISufiPaymentProvider, ITransientDependency
{
    public const string ProviderKey = "Shaparak.Melli";
    public const string TerminalIdParameter = "TerminalId";
    public const string MerchantIdParameter = "MerchantId";
    public const string TerminalKeyParameter = "TerminalKey";
    protected IHttpClientFactory HttpClientFactory { get; }
    protected MelliPaymentProviderOptions Options { get; }
    public virtual string Key => ProviderKey;
    public MelliPaymentProvider(IHttpClientFactory factory, IOptions<MelliPaymentProviderOptions> options) { HttpClientFactory = factory; Options = options.Value; }

    public virtual async Task<PaymentRequestResult> RequestAsync(PaymentProviderContext context, CancellationToken cancellationToken = default)
    {
        var terminal = Required(context.Parameters, TerminalIdParameter);
        var amount = ToRials(context.Amount, context.CurrencyCode);
        var result = await PostAsync<Response>(context.Environment, Options.RequestUrl, new
        {
            TerminalId = terminal,
            MerchantId = Required(context.Parameters, MerchantIdParameter),
            Amount = amount,
            SignData = Sign(Required(context.Parameters, TerminalKeyParameter), $"{terminal};{context.TrackingNumber};{amount}"),
            ReturnUrl = context.CallbackUrl,
            LocalDateTime = DateTimeOffset.UtcNow,
            OrderId = context.TrackingNumber.ToString()
        }, cancellationToken);
        return result.ResCode == 0 && !string.IsNullOrWhiteSpace(result.Token)
            ? new(true, result.Token, GatewayTransport.Redirect($"{Options.PaymentPageUrl}?token={Uri.EscapeDataString(result.Token)}"), "0", KeyFor(0))
            : new(false, null, null, result.ResCode?.ToString(), KeyFor(result.ResCode));
    }

    public virtual async Task<PaymentVerifyResult> VerifyAsync(PaymentCallbackContext context, CancellationToken cancellationToken = default)
    {
        context.CallbackValues.TryGetValue("ResCode", out var code);
        context.CallbackValues.TryGetValue("Token", out var token);
        context.CallbackValues.TryGetValue("OrderId", out var orderId);
        if (code != "0" || token != context.GatewayReference || orderId != context.TrackingNumber.ToString())
            return new(false, null, null, code, "Payments:Provider:Melli:CallbackRejected");
        var result = await PostAsync<VerifyResponse>(context.Environment, Options.VerificationUrl,
            new { token, SignData = Sign(Required(context.Parameters, TerminalKeyParameter), token) }, cancellationToken);
        var succeeded = result.ResCode == 0 && result.OrderId == context.TrackingNumber && result.Amount == ToRials(context.Amount, context.CurrencyCode);
        return new(succeeded, succeeded ? context.Amount : null, succeeded ? result.RetrivalRefNo : null, result.ResCode?.ToString(), KeyFor(result.ResCode));
    }

    public virtual Task<PaymentRefundResult> RefundAsync(PaymentRefundContext context, CancellationToken cancellationToken = default)
        => Task.FromResult(new PaymentRefundResult(false, null, null, "NOT_SUPPORTED", "Payments:RefundNotSupported"));

    protected virtual async Task<T> PostAsync<T>(GatewayEnvironment environment, string url, object body, CancellationToken cancellationToken) where T : new()
    {
        var target = environment == GatewayEnvironment.Sandbox && !string.IsNullOrWhiteSpace(Options.SandboxBaseUrl)
            ? new Uri(new Uri(Options.SandboxBaseUrl), new Uri(url).AbsolutePath).ToString() : url;
        using var response = await HttpClientFactory.CreateClient(MelliPaymentProviderOptions.HttpClientName).PostAsJsonAsync(target, body, cancellationToken);
        try { return JsonSerializer.Deserialize<T>(await response.Content.ReadAsStringAsync(cancellationToken), new JsonSerializerOptions(JsonSerializerDefaults.Web)) ?? new T(); }
        catch (JsonException) { return new T(); }
    }

    internal static string Sign(string base64Key, string data)
    {
        using var tripleDes = TripleDES.Create();
        tripleDes.Mode = CipherMode.ECB;
        tripleDes.Padding = PaddingMode.PKCS7;
        using var encryptor = tripleDes.CreateEncryptor(Convert.FromBase64String(base64Key), new byte[8]);
        var bytes = Encoding.UTF8.GetBytes(data);
        return Convert.ToBase64String(encryptor.TransformFinalBlock(bytes, 0, bytes.Length));
    }
    internal static long ToRials(decimal amount, string currency) { var value = currency.ToUpperInvariant() == "IRT" ? amount * 10 : currency.ToUpperInvariant() == "IRR" ? amount : throw new InvalidOperationException("Melli supports IRR and IRT."); if (value <= 0 || value != decimal.Truncate(value)) throw new InvalidOperationException("Melli requires whole rials."); return decimal.ToInt64(value); }
    protected static string Required(IReadOnlyDictionary<string, string> values, string key) => values.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value : throw new InvalidOperationException($"Melli parameter '{key}' is required.");
    protected static string KeyFor(int? code) => code == 0 ? "Payments:Provider:Melli:Succeeded" : $"Payments:Provider:Melli:Error:{code}";
    protected class Response { public int? ResCode { get; init; } public string? Token { get; init; } }
    protected sealed class VerifyResponse : Response { public long Amount { get; init; } public string? RetrivalRefNo { get; init; } public long OrderId { get; init; } }
}
