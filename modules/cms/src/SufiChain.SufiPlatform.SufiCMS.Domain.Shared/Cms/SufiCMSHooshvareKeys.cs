namespace SufiChain.SufiPlatform.SufiCMS;

/// <summary>
/// Stable platform hooshvare keys owned by the CMS module.
/// Keep values in sync with
/// <c>SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.PlatformHooshvareKeys</c>.
/// </summary>
public static class SufiCMSHooshvareKeys
{
    public const string LocalizationResourceName = "SufiCMS";
    public const int EntityVersion = 1;

    public const string SiteBuilder = "SufiCMS:SiteBuilder";
    public const string Writer = "SufiCMS:Writer";
    public const string SiteOps = "SufiCMS:SiteOps";

    public static readonly string[] All = [SiteBuilder, Writer, SiteOps];

    public static class Tools
    {
        public const string GetSiteContext = "cms.get_site_context";
        public const string ListBlocks = "cms.list_blocks";
        public const string ListPages = "cms.list_pages";
        public const string GetPage = "cms.get_page";
        public const string GetSection = "cms.get_section";
        public const string ListTags = "cms.list_tags";
        public const string MediaSearch = "cms.media.search";
        public const string MediaDescribe = "cms.media.describe";
        public const string MediaUsage = "cms.media.usage";
        public const string SeoAudit = "cms.seo.audit";
        public const string AccessibilityAudit = "cms.audit.accessibility";
        public const string PerformanceAudit = "cms.audit.performance";
        public const string AnalyticsSummary = "cms.analytics.summary";
        public const string EngagementPending = "cms.engagement.pending";

        public const string PatchPageSection = "cms.patch_page_section";
        public const string InsertSection = "cms.insert_section";
        public const string SavePageDraft = "cms.save_page_draft";
        public const string SaveTranslationDraft = "cms.save_translation_draft";
        public const string SeoSaveDraftMeta = "cms.seo.save_draft_meta";
        public const string EngagementDraftReply = "cms.engagement.draft_reply";

        public const string MediaRequestUpload = "cms.media.request_upload";
        public const string MediaProposeGenerate = "cms.media.propose_generate";
        public const string MediaPromoteAttachment = "cms.media.promote_attachment";
        public const string ProposeStyleChange = "cms.propose_style_change";
        public const string SaveSiteDraft = "cms.save_site_draft";
        public const string ProposeCssCleanup = "cms.propose_css_cleanup";
        public const string RedirectPropose = "cms.redirect.propose";
        public const string ImportFromUrl = "cms.import_from_url";
        public const string PublishPage = "cms.publish_page";

        public static readonly string[] SiteBuilderTools =
        [
            GetSiteContext, ListBlocks, ListPages, GetPage, GetSection, ListTags,
            MediaSearch, MediaDescribe, MediaUsage,
            PatchPageSection, InsertSection, SavePageDraft,
            MediaRequestUpload, MediaProposeGenerate, MediaPromoteAttachment,
            ProposeStyleChange, SaveSiteDraft, ImportFromUrl, PublishPage
        ];

        public static readonly string[] WriterTools =
        [
            GetSiteContext, ListBlocks, ListPages, GetPage, GetSection, ListTags,
            MediaSearch, MediaDescribe,
            PatchPageSection, SavePageDraft, SaveTranslationDraft, SeoSaveDraftMeta,
            MediaRequestUpload, MediaProposeGenerate, MediaPromoteAttachment, PublishPage
        ];

        public static readonly string[] SiteOpsTools =
        [
            GetSiteContext, ListPages, GetPage, MediaUsage,
            SeoAudit, AccessibilityAudit, PerformanceAudit, AnalyticsSummary, EngagementPending,
            SeoSaveDraftMeta, EngagementDraftReply,
            ProposeCssCleanup, RedirectPropose, PublishPage
        ];
    }

    public static class Context
    {
        public const string Surface = "surface";
        public const string PageId = "pageId";
        public const string PageKind = "pageKind";
        public const string IsSectionTemplate = "isSectionTemplate";
        public const string Culture = "culture";
        public const string TargetCulture = "targetCulture";
        public const string Operation = "operation";
        public const string SectionOutline = "sectionOutline";
        public const string SelectedSectionId = "selectedSectionId";
        public const string SelectedElementId = "selectedElementId";
        public const string SelectedOuterHtml = "selectedOuterHtml";
        public const string SelectedElementInstruction = "selectedElementInstruction";
        public const string SelectedHtml = "selectedHtml";
        public const string LastActionResult = "lastActionResult";

        public static class Surfaces
        {
            public const string PageEditor = "page-editor";
            public const string SiteSettings = "site-settings";
            public const string Onboarding = "onboarding";
            public const string Seo = "seo";
            public const string Analytics = "analytics";
            public const string Engagement = "engagement";
            public const string Site = "site";
            public const string ContentWizard = "content-wizard";
        }
    }

    public static class Shortcuts
    {
        public static class SiteBuilder
        {
            public const string AddSection = "AddSection";
            public const string ImproveSection = "ImproveSection";
            public const string ProposeDesignSystem = "ProposeDesignSystem";
        }

        public static class Writer
        {
            public const string DraftPost = "DraftPost";
            public const string Rewrite = "Rewrite";
            public const string SeoMeta = "SeoMeta";
            public const string Translate = "Translate";
        }

        public static class SiteOps
        {
            public const string AuditSite = "AuditSite";
            public const string AccessibilityCheck = "AccessibilityCheck";
            public const string PerformanceCheck = "PerformanceCheck";
            public const string SuggestRedirects = "SuggestRedirects";
            public const string ExplainTrend = "ExplainTrend";
            public const string DraftReply = "DraftReply";
        }
    }
}
