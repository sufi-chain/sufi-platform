namespace SufiChain.SufiPlatform.SufiFinance.Payments.Stripe;

public class StripePaymentProviderOptions
{
    public const string HttpClientName = "SufiFinance.Payments.Stripe";
    public string ApiBaseUrl { get; set; } = "https://api.stripe.com/v1/";
    public int WebhookSignatureToleranceSeconds { get; set; } = 300;
}
