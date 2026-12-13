namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.Pasargad;

public class PasargadPaymentProviderOptions
{
    public const string HttpClientName = "SufiFinance.Payments.Shaparak.Pasargad";
    public string ApiBaseUrl { get; set; } = "https://pep.shaparak.ir/";
    public string SandboxApiBaseUrl { get; set; } = "https://pep.shaparak.ir/";
    public string TokenPath { get; set; } = "Token/GetToken";
    public string PurchasePath { get; set; } = "Api/Payment/purchase";
    public string VerificationPath { get; set; } = "Api/Payment/Verify-Payment";
    public string RefundPath { get; set; } = "Api/Payment/Reverse-Transactions";
}
