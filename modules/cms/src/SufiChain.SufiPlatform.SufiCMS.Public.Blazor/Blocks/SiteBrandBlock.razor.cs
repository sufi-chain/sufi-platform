using SufiChain.SufiPlatform.SufiCMS;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Blocks;

/// <summary>Logo and name from Branding, linking home. Attributes: <c>variant</c> (<c>reverse</c>), <c>show-name</c>.</summary>
public partial class SiteBrandBlock : CmsBlockComponentBase
{
    protected string? LogoUrl =>
        string.Equals(Attr("variant"), "reverse", StringComparison.OrdinalIgnoreCase)
            ? Context.Site.Identity.LogoReverseUrl ?? Context.Site.Identity.LogoUrl
            : Context.Site.Identity.LogoUrl;

    protected bool ShowName => BoolAttr("show-name", false);

    protected string? ConfiguredName => Context.Site.Identity.Name;

    protected string VisibleName
    {
        get
        {
            var localized = L["Public:BrandName"];
            return CmsPublicChrome.VisibleBrandName(
                ConfiguredName,
                localized.ResourceNotFound ? null : localized.Value);
        }
    }
}
