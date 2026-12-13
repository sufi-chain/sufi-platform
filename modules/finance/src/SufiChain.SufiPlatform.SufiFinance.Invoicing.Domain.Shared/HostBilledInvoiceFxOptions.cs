namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;

/// <summary>
/// Invoices the host issues to a tenant (AI-credit purchases, SaaS subscriptions) convert with the
/// host rate only. A tenant's own customer invoices stay on the tenant rate table.
/// </summary>
public class HostBilledInvoiceFxOptions
{
    public List<string> ExternalReferencePrefixes { get; } = [];

    /// <summary>
    /// Thrown when a host-billed invoice needs a rate and neither the host setting nor a host manual row exists.
    /// </summary>
    public string MissingRateErrorCode { get; set; } = SufiFinanceInvoicingErrorCodes.FxRateUnavailable;
}
