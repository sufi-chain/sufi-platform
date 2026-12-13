namespace SufiChain.SufiPlatform.SufiCMS.Seo;

public static class CmsSitemapAlternates
{
    public const string XDefault = "x-default";

    /// <summary>
    /// Adds an <c>x-default</c> alternate pointing at the default culture when more than one language is listed.
    /// A single language is left unchanged.
    /// </summary>
    public static List<SitemapAlternateDto> WithXDefault(IReadOnlyList<SitemapAlternateDto>? alternates, string? defaultCulture)
    {
        var list = alternates?.ToList() ?? new List<SitemapAlternateDto>();
        if (list.Count < 2 || list.Any(alternate => string.Equals(alternate.Culture, XDefault, StringComparison.OrdinalIgnoreCase)))
        {
            return list;
        }

        var target = list.FirstOrDefault(alternate => string.Equals(alternate.Culture, defaultCulture, StringComparison.OrdinalIgnoreCase))
                     ?? list[0];
        list.Add(new SitemapAlternateDto { Culture = XDefault, Location = target.Location });
        return list;
    }
}
