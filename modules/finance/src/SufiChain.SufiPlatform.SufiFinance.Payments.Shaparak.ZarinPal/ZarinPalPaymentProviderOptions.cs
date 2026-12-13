namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.ZarinPal;

public class ZarinPalPaymentProviderOptions
{
    public const string HttpClientName = "SufiFinance.Payments.Shaparak.ZarinPal";

    public const int HttpTimeoutSeconds = 20;

    public string ApiRequestUrl { get; set; } = "https://api.zarinpal.com/pg/v4/payment/request.json";

    public string ApiVerificationUrl { get; set; } = "https://api.zarinpal.com/pg/v4/payment/verify.json";

    public string ApiRefundUrl { get; set; } = "https://api.zarinpal.com/pg/v4/payment/refund.json";

    public string PaymentPageUrl { get; set; } = "https://www.zarinpal.com/pg/StartPay/";

    public string SandboxApiRequestUrl { get; set; } = "https://sandbox.zarinpal.com/pg/v4/payment/request.json";

    public string SandboxApiVerificationUrl { get; set; } = "https://sandbox.zarinpal.com/pg/v4/payment/verify.json";

    public string SandboxApiRefundUrl { get; set; } = "https://sandbox.zarinpal.com/pg/v4/payment/refund.json";

    public string SandboxPaymentPageUrl { get; set; } = "https://sandbox.zarinpal.com/pg/StartPay/";

    public string ApiUnverifiedUrl { get; set; } = "https://api.zarinpal.com/pg/v4/payment/unVerified.json";

    public string SandboxApiUnverifiedUrl { get; set; } = "https://sandbox.zarinpal.com/pg/v4/payment/unVerified.json";

    public string ReportUrl { get; set; } = "https://next.zarinpal.com/api/v4/graphql";

    public string SandboxReportUrl { get; set; } = "https://sandbox.zarinpal.com/api/v4/graphql";
}
