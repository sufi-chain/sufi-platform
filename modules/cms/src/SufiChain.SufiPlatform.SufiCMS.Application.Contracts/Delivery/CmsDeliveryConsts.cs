namespace SufiChain.SufiPlatform.SufiCMS.Delivery
{
    public static class CmsDeliveryConsts
    {
        public const string RoutePrefix = "api/cms/delivery/v1";
        public const string PathPrefix = "/api/cms/delivery";

        /// <summary>
        /// OpenIddict scope that a client-credentials client needs to read drafts. The client also needs the
        /// <c>SufiCMS.Pages</c> permission granted to the client.
        /// </summary>
        public const string PreviewScope = "SufiCMS.Delivery.Preview";

        /// <summary>
        /// OpenIddict scope for the public host. Grant only <c>SufiCMS.Delivery.Read</c>. Published reads stay
        /// anonymous until <c>SufiCMS:Delivery:RequireReadScopeForClientTokens</c> is turned on.
        /// </summary>
        public const string ReadScope = "SufiCMS.Delivery.Read";

        /// <summary>Response header carrying the publish stamp. Batch B purges its output cache when this changes.</summary>
        public const string StampHeader = "X-SufiCMS-Stamp";

        public const string MediaPathPrefix = "/cms/media";
        public const string AssetPathPrefix = "/cms/assets";

        /// <summary>
        /// <c>HttpContext.Items</c> key set by a public render that must not be shared between visitors
        /// (interactive islands, per-visitor output); the output cache then skips storing the response.
        /// </summary>
        public const string NoOutputCacheItemKey = "SufiCMS.OutputCache.NoStore";
    }

    /// <summary>Culture of a public CMS request, stored in <c>HttpContext.Items</c> for the host document.</summary>
    public class CmsRequestCulture
    {
        public const string ItemKey = "SufiCMS.RequestCulture";

        public string Name { get; set; } = string.Empty;
        public bool IsRightToLeft { get; set; }
    }

    /// <summary>Delivery API <c>site</c> response.</summary>
    public class CmsDeliverySiteDto
    {
        public CmsSiteDto Site { get; set; } = new CmsSiteDto();
        public System.Collections.Generic.List<CmsNavigationItemDto> Navigation { get; set; } = new System.Collections.Generic.List<CmsNavigationItemDto>();
    }
}
