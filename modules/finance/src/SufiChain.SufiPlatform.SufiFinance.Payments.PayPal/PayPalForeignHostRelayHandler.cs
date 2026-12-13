using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.SufiCom.Outbound;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.PayPal;

public sealed class PayPalForeignHostRelayHandler : PaymentRelaySigningHandlerBase
{
    private readonly PayPalPaymentProviderOptions _options;

    public PayPalForeignHostRelayHandler(
        IForeignHostOutboundTransport transport,
        IOptions<PayPalPaymentProviderOptions> options)
        : base(
            transport.Current.PaymentRelay ? transport.Current.PaymentBaseUrl : null,
            transport.Current.SharedKey)
    {
        _options = options.Value;
    }

    protected override bool TryBuildRelayPath(Uri providerUri, out string relayPath)
    {
        string? environment = null;
        if (HasOrigin(providerUri, _options.SandboxApiBaseUrl))
        {
            environment = "sandbox";
        }
        else if (HasOrigin(providerUri, _options.ApiBaseUrl))
        {
            environment = "live";
        }

        if (environment == null ||
            !string.IsNullOrEmpty(providerUri.Query) ||
            !string.IsNullOrEmpty(providerUri.Fragment))
        {
            relayPath = string.Empty;
            return false;
        }

        relayPath = $"/api/payments/relay/paypal/{environment}/{EscapeProviderPath(providerUri)}";
        return true;
    }
}
