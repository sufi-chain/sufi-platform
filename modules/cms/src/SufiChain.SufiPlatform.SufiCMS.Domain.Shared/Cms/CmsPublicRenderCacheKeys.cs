namespace SufiChain.SufiPlatform.SufiCMS;

/// <summary>
/// Shared revision for rendered public CMS pages.
/// A page or post document is not stored. Home, blog index, and other CMS pages keep this
/// revision and are dropped when it changes. PublicHost reads the same distributed key.
/// </summary>
public static class CmsPublicRenderCacheKeys
{
    public const string Epoch = "cms:public-render-epoch";
}
