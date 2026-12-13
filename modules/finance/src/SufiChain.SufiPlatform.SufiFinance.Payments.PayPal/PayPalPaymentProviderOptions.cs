namespace SufiChain.SufiPlatform.SufiFinance.Payments.PayPal;

public class PayPalPaymentProviderOptions
{
    public const string HttpClientName = "SufiFinance.Payments.PayPal";
    public string ApiBaseUrl { get; set; } = "https://api-m.paypal.com/";
    public string SandboxApiBaseUrl { get; set; } = "https://api-m.sandbox.paypal.com/";
}
