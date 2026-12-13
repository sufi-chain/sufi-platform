namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.Saman;

public class SamanPaymentProviderOptions
{
    public const string HttpClientName = "SufiFinance.Payments.Shaparak.Saman";
    public string PaymentPageUrl { get; set; } = "https://sep.shaparak.ir/OnlinePG/OnlinePG";
    public string ApiTokenUrl { get; set; } = "https://sep.shaparak.ir/onlinepg/onlinepg";
    public string ApiVerificationUrl { get; set; } = "https://sep.shaparak.ir/verifyTxnRandomSessionkey/ipg/VerifyTransaction";
    public string ApiReverseUrl { get; set; } = "https://sep.shaparak.ir/verifyTxnRandomSessionkey/ipg/ReverseTransaction";
}
