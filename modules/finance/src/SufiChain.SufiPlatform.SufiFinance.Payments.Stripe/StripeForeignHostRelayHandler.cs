using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.SufiCom.Outbound;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Stripe;

public sealed class StripeForeignHostRelayHandler : PaymentRelaySigningHandlerBase
{
    private readonly StripePaymentProviderOptions _options;

    public StripeForeignHostRelayHandler(
        IForeignHostOutboundTransport transport,
        IOptions<StripePaymentProviderOptions> options)
        : base(
            transport.Current.PaymentRelay ? transport.Current.PaymentBaseUrl : null,
            transport.Current.SharedKey)
    {
        _options = options.Value;
    }

    protected override bool TryBuildRelayPath(Uri providerUri, out string relayPath)
    {
        if (!HasOrigin(providerUri, _options.ApiBaseUrl) ||
            !string.IsNullOrEmpty(providerUri.Query) ||
            !string.IsNullOrEmpty(providerUri.Fragment))
        {
            relayPath = string.Empty;
            return false;
        }

        relayPath = $"/api/payments/relay/stripe/default/{EscapeProviderPath(providerUri)}";
        return true;
    }
}
