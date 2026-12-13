using System.Collections.Generic;
using SufiChain.SufiPlatform.Branding;

namespace SufiChain.SufiPlatform.Branding.Tenancy;

/// <summary>
/// Options for tenant-aware branding and domain resolution.
/// <para>
/// <see cref="BaseDomains"/> lists the host suffixes used to derive a tenant from the
/// request host. For example, with <c>"console.local"</c> in the list, a request to
/// <c>acme.console.local</c> resolves the tenant named <c>acme</c>.
/// </para>
/// <para>
/// In development set this to <c>["console.local"]</c>; in production read it from
/// <c>Branding:BaseDomains</c> in <c>appsettings.json</c>.
/// </para>
/// </summary>
public class BrandingOptions
{
    /// <summary>
    /// Base domain suffixes used for subdomain-based tenant resolution.
    /// A domain format of <c>{0}.console.local</c> is registered for each base domain.
    /// </summary>
    public List<string> BaseDomains { get; } = new();

    /// <summary>
    /// When <c>{tenant}.{basedomain}</c> matching is too restrictive, set complete
    /// tenant formats here, such as <c>stage.{0}.example.com</c>.
    /// Leave empty to rely only on <see cref="BaseDomains"/>.
    /// </summary>
    public List<string> DomainFormats { get; } = new();
}
