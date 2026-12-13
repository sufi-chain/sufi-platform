namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.Mellat;

public class MellatPaymentProviderOptions
{
    public const string HttpClientName = "SufiFinance.Payments.Shaparak.Mellat";

    public string ApiUrl { get; set; } = "https://bpm.shaparak.ir/pgwchannel/services/pgw";
    public string PaymentPageUrl { get; set; } = "https://bpm.shaparak.ir/pgwchannel/startpay.mellat";
}
