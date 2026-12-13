namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public abstract record GatewayTransport
{
    private GatewayTransport()
    {
    }

    public sealed record RedirectTransport(Uri Url) : GatewayTransport;
    public sealed record FormTransport(Uri Url, IReadOnlyDictionary<string, string> HiddenFields) : GatewayTransport;

    /// <summary>
    /// Bank-transfer instructions shown to the payer. There is no external redirect.
    /// </summary>
    public sealed record InstructionsTransport(IReadOnlyDictionary<string, string> Fields) : GatewayTransport;

    public static GatewayTransport Redirect(string url) => new RedirectTransport(new Uri(url, UriKind.Absolute));

    public static GatewayTransport Form(string url, IReadOnlyDictionary<string, string> hiddenFields)
        => new FormTransport(new Uri(url, UriKind.Absolute), hiddenFields);

    public static GatewayTransport Instructions(IReadOnlyDictionary<string, string> fields)
        => new InstructionsTransport(fields);
}
