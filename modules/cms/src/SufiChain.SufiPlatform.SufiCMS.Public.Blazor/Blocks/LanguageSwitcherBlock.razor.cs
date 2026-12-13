namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Blocks;

/// <summary>Links to the variants of the current page that exist; cultures without a variant are not offered.</summary>
public partial class LanguageSwitcherBlock : CmsBlockComponentBase
{
    public const string StylePath = "/_content/SufiChain.SufiPlatform.SufiCMS.Public.Blazor/cms-language-switcher.css";
    public const string ScriptPath = "/_content/SufiChain.SufiPlatform.SufiCMS.Public.Blazor/cms-language-switcher.js";

    protected IReadOnlyList<CmsLanguageLink> Links { get; private set; } = Array.Empty<CmsLanguageLink>();

    protected string PanelId { get; } = "cms-lang-" + Guid.NewGuid().ToString("N");

    protected string ScriptTag => "<script src=\"" + ScriptPath + "\" defer></script>";

    protected override void OnParametersSet()
    {
        // sufi-chain#359: the link building lives in CmsLanguageSwitcher so the switch targets are unit-tested;
        // the default culture's unprefixed URL is cookie-driven and would not switch the language.
        Links = CmsLanguageSwitcher.Resolve(Context);
    }
}
