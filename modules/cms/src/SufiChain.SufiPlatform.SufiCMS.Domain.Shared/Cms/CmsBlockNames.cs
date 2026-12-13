namespace SufiChain.SufiPlatform.SufiCMS;

/// <summary>
/// Names used in <c>&lt;cms-block name="..."&gt;</c> tags. <see cref="PageContent"/> is a composer slot
/// in templates, not a registered block.
/// </summary>
public static class CmsBlockNames
{
    public const string TagName = "cms-block";
    public const string NameAttribute = "name";

    public const string PageContent = "page.content";
    public const string BlogList = "blog.list";
    public const string BlogPost = "blog.post";
    public const string BlogRelated = "blog.related";
    public const string TagCloud = "tag.cloud";
    public const string Menu = "menu";
    public const string Form = "form";
    public const string Partial = "partial";
    public const string Breadcrumb = "breadcrumb";
    public const string Engagement = "engagement";
    public const string LanguageSwitcher = "language.switcher";
    public const string AccountLogin = "account.login";
    public const string Search = "search";
    public const string CookieConsent = "cookie.consent";
    public const string AuthorCard = "author.card";
    public const string SiteBrand = "site.brand";
    public const string IslandTest = "island.test";
}
