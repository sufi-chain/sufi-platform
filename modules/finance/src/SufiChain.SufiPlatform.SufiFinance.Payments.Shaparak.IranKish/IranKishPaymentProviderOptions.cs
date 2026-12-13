namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.IranKish;
public class IranKishPaymentProviderOptions
{
    public const string HttpClientName = "SufiFinance.Payments.Shaparak.IranKish";
    public string PaymentPageUrl { get; set; } = "https://ikc.shaparak.ir/iuiv3/IPG/Index";
    public string ApiTokenUrl { get; set; } = "https://ikc.shaparak.ir/api/v3/tokenization/make";
    public string ApiVerificationUrl { get; set; } = "https://ikc.shaparak.ir/api/v3/confirmation/purchase";
}
