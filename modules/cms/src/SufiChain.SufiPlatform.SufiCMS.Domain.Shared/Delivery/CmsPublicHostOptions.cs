namespace SufiChain.SufiPlatform.SufiCMS;

/// <summary>
/// Host names for tenant public sites. Code defaults match production; stage overrides <see cref="StageHost"/>
/// and <see cref="MainHost"/> in configuration. This type does not read the console auth cookie.
/// </summary>
public class CmsPublicHostOptions
{
    public const string SectionName = "SufiCMS:PublicHost";

    public string BaseDomain { get; set; } = "sufichain.com";

    /// <summary>Stage console host, for example stage.sufichain.com. It is a host site, not the tenant named stage.</summary>
    public string? StageHost { get; set; }

    /// <summary>Origin used when a tenant host must send a host-site path back to the main site. Empty uses <see cref="BaseDomain"/>.</summary>
    public string? MainHost { get; set; }

    public string Scheme { get; set; } = "https";

    public int MapCacheSeconds { get; set; } = 60;

    /// <summary>DNS TXT lookup timeout in seconds. 0 means no timeout. A timeout is opt-in through configuration.</summary>
    public int DnsLookupSeconds { get; set; }
}
