namespace SufiChain.SufiPlatform.SufiCMS.Delivery;

public static class CmsDeliveryRobots
{
    public const string DisallowAll = "User-agent: *\nDisallow: /\n";

    public static CmsDeliveryRobotsDto Build(string? storedBody, string? environmentName, string? host)
    {
        var environment = string.IsNullOrWhiteSpace(environmentName) ? "Production" : environmentName.Trim();
        var production = string.Equals(environment, "Production", StringComparison.OrdinalIgnoreCase);
        return new CmsDeliveryRobotsDto
        {
            Host = CmsPublicHosts.Normalize(host) ?? string.Empty,
            Environment = environment,
            NoIndex = !production,
            Body = production
                ? CmsRobotsDocument.Apply(storedBody, SitemapUrl(host), disallowSearch: true)
                : DisallowAll
        };
    }

    public static string? SitemapUrl(string? host)
    {
        var name = CmsPublicHosts.Normalize(host);
        return string.IsNullOrEmpty(name) ? null : "https://" + name + "/sitemap.xml";
    }
}
