using System.Globalization;
using System.Net;
using System.Text;
using System.Xml.Linq;
using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.AsanPardakht;

public class AsanPardakhtPaymentProvider : ISufiPaymentProvider, ITransientDependency
{
    public const string ProviderKey = "Shaparak.AsanPardakht";
    public const string MerchantConfigurationIdParameter = "MerchantConfigurationId";
    public const string UsernameParameter = "Username";
    public const string PasswordParameter = "Password";
    public const string KeyParameter = "Key";
    public const string IvParameter = "IV";
    protected IHttpClientFactory HttpClientFactory { get; }
    protected AsanPardakhtPaymentProviderOptions Options { get; }
    public virtual string Key => ProviderKey;
    public AsanPardakhtPaymentProvider(IHttpClientFactory factory, IOptions<AsanPardakhtPaymentProviderOptions> options) { HttpClientFactory = factory; Options = options.Value; }

    public virtual async Task<PaymentRequestResult> RequestAsync(PaymentProviderContext context, CancellationToken cancellationToken = default)
    {
        var amount = ToRials(context.Amount, context.CurrencyCode);
        var raw = string.Join(",", "1", Required(context.Parameters, UsernameParameter), Required(context.Parameters, PasswordParameter),
            context.TrackingNumber, amount, DateTimeOffset.UtcNow.ToString("yyyyMMdd hhmmss", CultureInfo.InvariantCulture), "", context.CallbackUrl, "0");
        var encrypted = await TransformAsync(context.Environment, true, raw, context.Parameters, cancellationToken);
        var response = await PostSoapAsync(context.Environment, Options.ApiUrl,
            Envelope("RequestOperation",
                ("merchantConfigurationID", Required(context.Parameters, MerchantConfigurationIdParameter)),
                ("encryptedRequest", encrypted)), cancellationToken);
        var result = Node(response, "RequestOperationResult")?.Split(',') ?? [];
        if (result.Length != 2 || result[0] != "0" || string.IsNullOrWhiteSpace(result[1]))
            return new(false, null, null, result.FirstOrDefault(), KeyFor(result.FirstOrDefault()));
        return new(true, result[1], GatewayTransport.Form(Options.PaymentPageUrl,
            new Dictionary<string, string> { ["RefId"] = result[1] }), "0", KeyFor("0"));
    }

    public virtual async Task<PaymentVerifyResult> VerifyAsync(PaymentCallbackContext context, CancellationToken cancellationToken = default)
    {
        if (!context.CallbackValues.TryGetValue("ReturningParams", out var returning) || string.IsNullOrWhiteSpace(returning))
            return new(false, null, null, "MISSING_CALLBACK", "Payments:Provider:AsanPardakht:InvalidCallback");
        var decrypted = await TransformAsync(context.Environment, false, returning, context.Parameters, cancellationToken);
        var values = decrypted.Split(',');
        if (values.Length < 8)
            return new(false, null, null, "INVALID_CALLBACK", "Payments:Provider:AsanPardakht:InvalidCallback");
        var succeeded = values[3] is "0" or "00";
        if (!succeeded || !long.TryParse(values[0], out var paidRials) || paidRials != ToRials(context.Amount, context.CurrencyCode))
            return new(false, null, null, values[3], succeeded ? "Payments:Provider:AsanPardakht:AmountMismatch" : KeyFor(values[3]));

        var credentials = await TransformAsync(context.Environment, true,
            $"{Required(context.Parameters, UsernameParameter)},{Required(context.Parameters, PasswordParameter)}", context.Parameters, cancellationToken);
        var verifyResponse = await PostSoapAsync(context.Environment, Options.ApiUrl,
            Envelope("RequestVerification",
                ("merchantConfigurationID", Required(context.Parameters, MerchantConfigurationIdParameter)),
                ("encryptedCredentials", credentials), ("payGateTranID", values[5])), cancellationToken);
        var verifyCode = Node(verifyResponse, "RequestVerificationResult");
        if (verifyCode != "500") return new(false, null, null, verifyCode, KeyFor(verifyCode));

        var settleResponse = await PostSoapAsync(context.Environment, Options.ApiUrl,
            Envelope("RequestReconciliation",
                ("merchantConfigurationID", Required(context.Parameters, MerchantConfigurationIdParameter)),
                ("encryptedCredentials", credentials), ("payGateTranID", values[5])), cancellationToken);
        var settleCode = Node(settleResponse, "RequestReconciliationResult");
        return new(settleCode == "600", settleCode == "600" ? context.Amount : null,
            settleCode == "600" ? values[6] : null, settleCode, KeyFor(settleCode));
    }

    public virtual Task<PaymentRefundResult> RefundAsync(PaymentRefundContext context, CancellationToken cancellationToken = default)
        => Task.FromResult(new PaymentRefundResult(false, null, null, "NOT_SUPPORTED", "Payments:RefundNotSupported"));

    protected virtual async Task<string> TransformAsync(GatewayEnvironment environment, bool encrypt, string input, IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken)
    {
        var operation = encrypt ? "EncryptInAES" : "DecryptInAES";
        var response = await PostSoapAsync(environment, encrypt ? Options.EncryptUrl : Options.DecryptUrl,
            Envelope(operation, ("aesKey", Required(parameters, KeyParameter)), ("aesVector", Required(parameters, IvParameter)),
                (encrypt ? "toBeEncrypted" : "toBeDecrypted", input)), cancellationToken);
        return Node(response, operation + "Result") ?? throw new InvalidOperationException($"AsanPardakht {operation} returned no value.");
    }

    protected virtual async Task<string> PostSoapAsync(GatewayEnvironment environment, string url, string xml, CancellationToken cancellationToken)
    {
        var target = environment == GatewayEnvironment.Sandbox && !string.IsNullOrWhiteSpace(Options.SandboxBaseUrl)
            ? new Uri(new Uri(Options.SandboxBaseUrl), new Uri(url).PathAndQuery).ToString() : url;
        using var request = new HttpRequestMessage(HttpMethod.Post, target) { Content = new StringContent(xml, Encoding.UTF8, "text/xml") };
        using var response = await HttpClientFactory.CreateClient(AsanPardakhtPaymentProviderOptions.HttpClientName).SendAsync(request, cancellationToken);
        return await response.Content.ReadAsStringAsync(cancellationToken);
    }

    internal static string Envelope(string operation, params (string Name, string Value)[] values)
    {
        var body = string.Concat(values.Select(value => $"<tem:{value.Name}>{WebUtility.HtmlEncode(value.Value)}</tem:{value.Name}>"));
        return $"<soapenv:Envelope xmlns:soapenv=\"http://schemas.xmlsoap.org/soap/envelope/\" xmlns:tem=\"http://tempuri.org/\"><soapenv:Body><tem:{operation}>{body}</tem:{operation}></soapenv:Body></soapenv:Envelope>";
    }
    internal static string? Node(string xml, string localName) { try { return XDocument.Parse(xml).Descendants().FirstOrDefault(x => x.Name.LocalName == localName)?.Value; } catch { return null; } }
    internal static long ToRials(decimal amount, string currency) { var value = currency.ToUpperInvariant() == "IRT" ? amount * 10 : currency.ToUpperInvariant() == "IRR" ? amount : throw new InvalidOperationException("AsanPardakht supports IRR and IRT."); if (value <= 0 || value != decimal.Truncate(value)) throw new InvalidOperationException("AsanPardakht requires whole rials."); return decimal.ToInt64(value); }
    protected static string Required(IReadOnlyDictionary<string, string> values, string key) => values.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value : throw new InvalidOperationException($"AsanPardakht parameter '{key}' is required.");
    protected static string KeyFor(string? code) => code is "0" or "500" or "600" ? "Payments:Provider:AsanPardakht:Succeeded" : $"Payments:Provider:AsanPardakht:Error:{code}";
}
