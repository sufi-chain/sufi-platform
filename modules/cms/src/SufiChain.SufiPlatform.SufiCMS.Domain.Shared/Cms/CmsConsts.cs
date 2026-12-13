namespace SufiChain.SufiPlatform.SufiCMS;

public static class CMSConsts
{
    public const string ModuleName = "SufiCMS";

    public const string MenuContextType = "SufiCMS";

    /// <summary>Menus-module context of the seeded public landing menu.</summary>
    public const string DefaultNavigationMenuContextType = "Public";

    /// <summary>Name of the seeded public landing menu used when the site has not chosen one.</summary>
    public const string DefaultNavigationMenuName = "Default";
    public const string TagScope = "suficms";
    public const string CategoryTagScope = "suficms-category";
    public const string TagLinkEntityType = "Page";
    public const string HomeSlug = "home";

    /// <summary>Optional page that replaces the built-in <c>/blog</c> index.</summary>
    public const string BlogSlug = "blog";

    /// <summary>Optional page that replaces the built-in <c>/search</c> results page.</summary>
    public const string SearchSlug = "search";
    public const string NotFoundSlug = "not-found";
    public const string BlogTemplateSlug = "blog-post-template";
    public const string SiteHeaderSlug = "site-header";
    public const string SiteFooterSlug = "site-footer";

    public const string MediaStructureKey = "cms-media";
    public const string MediaUploadsFolder = "/cms-media/Uploads";
    public const string MediaGeneratedFolder = "/cms-media/Generated";
    public const string MediaPagesFolder = "/cms-media/Pages";
    public const string MediaEntityType = "SufiCMS.Media";
    public const string PageEntityType = "SufiCMS.Page";
    public const string MediaUrlPrefix = "/cms/media/";
    public const string AssetUrlPrefix = "/cms/assets/";
    public const long MaxMediaFileSizeBytes = 10L * 1024 * 1024;

    public const int AutosaveMergeWindowMinutes = 5;
    public const int MaxRevisionsPerVariant = 50;
    public const int EditLockMinutes = 2;
    public const int DefaultSharePreviewTtlHours = 72;
    public const int PendingActionTtlHours = 24;
    public const int WebhookMaxFailures = 10;

    public const int MaxKeyLength = 128;
    public const int MaxNameLength = 128;
    public const int MaxDisplayNameLength = 256;
    public const int MaxSlugLength = 200;
    public const int MaxCultureLength = 16;
    public const int MaxTitleLength = 512;
    public const int MaxExcerptLength = 2048;
    public const int MaxRouteLength = 1024;
    public const int MaxUrlLength = 2048;
    public const int MaxHostLength = 253;
    public const int MaxAnalyticsTrackKeyLength = 256;
    public const int MaxAnalyticsReferrerLength = 1024;
    public const int MaxAnalyticsSessionKeyLength = 128;

    /// <summary>Maximum body for an anonymous public analytics capture. Larger posts are rejected.</summary>
    public const int MaxAnalyticsCaptureBodyBytes = 8 * 1024;
    public const int MaxCommentBodyLength = 4000;
    public const int MaxDescriptionLength = 1024;
    public const int MaxMetaDescriptionLength = 1024;
    public const int MaxHtmlLength = 1_000_000;
    public const int MaxCssLength = 500_000;
    public const int MaxJsLength = 500_000;
    public const int MaxHashLength = 64;
    public const int MaxReviewNoteLength = 4000;
    public const int MaxDesignTokensLength = 32_000;
    public const int MaxDesignNotesLength = 16_000;
    public const int MaxListLength = 8000;
    public const int MaxPayloadJsonLength = 250_000;
    public const int MaxRobotsBodyLength = 8000;
    public const int MaxWebhookEventsLength = 512;
    public const int MaxWebhookSecretLength = 1024;
    public const int MaxWebhookStatusLength = 512;
}
