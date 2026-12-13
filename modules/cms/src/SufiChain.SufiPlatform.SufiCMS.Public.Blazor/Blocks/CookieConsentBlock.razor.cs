namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Blocks;

/// <summary>
/// Consent banner shown until the visitor chooses. Stores <c>sufi_cms_consent</c> (<c>granted</c>/<c>denied</c>)
/// and dispatches <c>sufi-cms-consent</c>, which starts analytics when consent is required.
/// Attributes: <c>message</c>, <c>policy-url</c> (site-relative), <c>always</c> (show even when consent is off).
/// </summary>
public partial class CookieConsentBlock : CmsBlockComponentBase
{
    public const string ScriptPath = "/_content/SufiChain.SufiPlatform.SufiCMS.Public.Blazor/cms-consent.js";

    protected string? PolicyUrl =>
        Attr("policy-url") is { } url && url.StartsWith('/') && !url.StartsWith("//", StringComparison.Ordinal) ? url : null;

    protected string ScriptTag => "<script src=\"" + ScriptPath + "\" defer></script>";
}
