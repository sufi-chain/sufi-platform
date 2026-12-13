namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.Melli;
public class MelliPaymentProviderOptions
{
    public const string HttpClientName = "SufiFinance.Payments.Shaparak.Melli";
    public string PaymentPageUrl { get; set; } = "https://sadad.shaparak.ir/VPG/Purchase";
    public string RequestUrl { get; set; } = "https://sadad.shaparak.ir/VPG/api/v0/Request/PaymentRequest";
    public string VerificationUrl { get; set; } = "https://sadad.shaparak.ir/VPG/api/v0/Advice/Verify";
    public string? SandboxBaseUrl { get; set; }
}
