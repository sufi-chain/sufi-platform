using System.Globalization;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCMS.Site;

/// <summary>
/// Per-tenant site configuration: global CSS/JS, design system, layout partials, cultures and delivery options.
/// Site identity (name, logo, favicon) comes from Branding and is not stored here.
/// </summary>
public class SiteSettings : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    private static readonly char[] ListSeparators = ['\n', '\r', ',', ';'];

    public Guid? TenantId { get; protected set; }

    public string? DraftCss { get; protected set; }
    public string? DraftJs { get; protected set; }
    public string? PublishedCss { get; protected set; }
    public string? PublishedJs { get; protected set; }
    public string? PublishedHash { get; protected set; }
    public DateTime? PublishedAt { get; protected set; }

    /// <summary>Newline-separated, ordered external stylesheet URLs.</summary>
    public string? ExternalStylesheetUrls { get; protected set; }

    /// <summary>Newline-separated, ordered external script URLs.</summary>
    public string? ExternalScriptUrls { get; protected set; }

    public Guid? HeaderPartialId { get; protected set; }
    public Guid? FooterPartialId { get; protected set; }
    public Guid? NavigationMenuId { get; protected set; }

    /// <summary>JSON object of CSS custom properties, e.g. <c>{"--cms-color-primary":"#0067A5"}</c>.</summary>
    public string DesignTokens { get; protected set; } = "{}";
    public string? DesignNotes { get; protected set; }
    public bool AllowPageLevelStyles { get; protected set; }

    public string DefaultCulture { get; protected set; } = "en";

    /// <summary>Comma-separated culture codes; RTL is derived from culture data.</summary>
    public string EnabledCultures { get; protected set; } = "en";

    public Guid? NotFoundPageId { get; protected set; }
    public Guid? ErrorPageId { get; protected set; }
    public bool CookieConsentEnabled { get; protected set; }

    /// <summary>Newline-separated origins allowed to call the delivery API from browsers.</summary>
    public string? DeliveryCorsOrigins { get; protected set; }

    /// <summary>
    /// Newline-separated public host names for this tenant (sufichain.com). Empty means rc.1 serves the host tenant
    /// for every request host. This is not the SaaS console domain list.
    /// </summary>
    public string? PublicHosts { get; protected set; }

    public int SharePreviewTtlHours { get; protected set; } = CMSConsts.DefaultSharePreviewTtlHours;
    public bool OnboardingCompleted { get; protected set; }

    protected SiteSettings() { }

    public SiteSettings(Guid id, string defaultCulture, Guid? tenantId = null) : base(id)
    {
        TenantId = tenantId;
        SetCultures(defaultCulture, [defaultCulture]);
    }

    public virtual void SetDraftAssets(string? css, string? js)
    {
        DraftCss = Check.Length(css, nameof(css), CMSConsts.MaxCssLength);
        DraftJs = Check.Length(js, nameof(js), CMSConsts.MaxJsLength);
    }

    /// <summary>Puts the published CSS and JavaScript back into the draft.</summary>
    public virtual void DiscardDraftAssets()
    {
        DraftCss = PublishedCss;
        DraftJs = PublishedJs;
    }

    public virtual bool DraftScriptDiffersFromPublished()
    {
        return !string.Equals((DraftJs ?? string.Empty).Trim(), (PublishedJs ?? string.Empty).Trim(), StringComparison.Ordinal);
    }

    public virtual void PublishAssets(string hash, DateTime now)
    {
        PublishedCss = DraftCss;
        PublishedJs = DraftJs;
        PublishedHash = Check.Length(hash, nameof(hash), CMSConsts.MaxHashLength);
        PublishedAt = now;
    }

    public virtual void SetExternalUrls(IEnumerable<string>? stylesheets, IEnumerable<string>? scripts)
    {
        ExternalStylesheetUrls = Check.Length(JoinList(stylesheets), nameof(stylesheets), CMSConsts.MaxListLength);
        ExternalScriptUrls = Check.Length(JoinList(scripts), nameof(scripts), CMSConsts.MaxListLength);
    }

    public virtual void SetLayout(Guid? headerPartialId, Guid? footerPartialId, Guid? navigationMenuId)
    {
        HeaderPartialId = headerPartialId;
        FooterPartialId = footerPartialId;
        NavigationMenuId = navigationMenuId;
    }

    public virtual void SetDesignSystem(string? designTokensJson, string? designNotes, bool allowPageLevelStyles)
    {
        DesignTokens = Check.Length(string.IsNullOrWhiteSpace(designTokensJson) ? "{}" : designTokensJson!.Trim(), nameof(designTokensJson), CMSConsts.MaxDesignTokensLength)!;
        DesignNotes = Check.Length(designNotes?.Trim(), nameof(designNotes), CMSConsts.MaxDesignNotesLength);
        AllowPageLevelStyles = allowPageLevelStyles;
    }

    public virtual void SetCultures(string defaultCulture, IEnumerable<string> enabledCultures)
    {
        var normalizedDefault = Check.NotNullOrWhiteSpace(defaultCulture, nameof(defaultCulture), CMSConsts.MaxCultureLength).Trim();
        var list = enabledCultures
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim())
            .Prepend(normalizedDefault)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        DefaultCulture = normalizedDefault;
        EnabledCultures = Check.Length(string.Join(",", list), nameof(enabledCultures), CMSConsts.MaxListLength)!;
    }

    public virtual void SetStatusPages(Guid? notFoundPageId, Guid? errorPageId)
    {
        NotFoundPageId = notFoundPageId;
        ErrorPageId = errorPageId;
    }

    public virtual void SetPrivacy(bool cookieConsentEnabled) => CookieConsentEnabled = cookieConsentEnabled;

    public virtual void SetDelivery(IEnumerable<string>? corsOrigins, int sharePreviewTtlHours)
    {
        DeliveryCorsOrigins = Check.Length(JoinList(corsOrigins), nameof(corsOrigins), CMSConsts.MaxListLength);
        SharePreviewTtlHours = Math.Clamp(sharePreviewTtlHours, 1, 24 * 30);
    }

    public virtual void SetPublicHosts(IEnumerable<string>? hosts)
    {
        PublicHosts = Check.Length(JoinList(CmsPublicHosts.NormalizeMany(hosts)), nameof(hosts), CMSConsts.MaxListLength);
    }

    public virtual void CompleteOnboarding() => OnboardingCompleted = true;

    public virtual IReadOnlyList<string> GetEnabledCultures() => SplitList(EnabledCultures);
    public virtual IReadOnlyList<string> GetExternalStylesheets() => SplitList(ExternalStylesheetUrls);
    public virtual IReadOnlyList<string> GetExternalScripts() => SplitList(ExternalScriptUrls);
    public virtual IReadOnlyList<string> GetDeliveryCorsOrigins() => SplitList(DeliveryCorsOrigins);
    public virtual IReadOnlyList<string> GetPublicHosts() => SplitList(PublicHosts);

    public virtual bool IsCultureEnabled(string? culture)
    {
        return !string.IsNullOrWhiteSpace(culture)
               && GetEnabledCultures().Contains(culture!, StringComparer.OrdinalIgnoreCase);
    }

    public static bool IsRightToLeft(string culture)
    {
        try
        {
            return CultureInfo.GetCultureInfo(culture).TextInfo.IsRightToLeft;
        }
        catch (CultureNotFoundException)
        {
            return false;
        }
    }

    private static string? JoinList(IEnumerable<string>? values)
    {
        if (values == null)
        {
            return null;
        }

        var list = values.Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v.Trim()).Distinct().ToList();
        return list.Count == 0 ? null : string.Join("\n", list);
    }

    private static IReadOnlyList<string> SplitList(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? Array.Empty<string>()
            : value!.Split(ListSeparators, StringSplitOptions.RemoveEmptyEntries).Select(v => v.Trim()).Where(v => v.Length > 0).ToList();
    }
}
