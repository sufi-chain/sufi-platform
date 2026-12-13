namespace SufiChain.SufiPlatform.SufiCMS.Site;

/// <summary>
/// Discard keeps the draft that is about to be thrown away (so a revision can restore it)
/// and copies the published CSS and JavaScript back onto the draft.
/// </summary>
public static class SiteAssetDiscard
{
    public static bool RequiresEditScripts(SiteSettings settings)
    {
        return settings.DraftScriptDiffersFromPublished();
    }

    public static (string? Css, string? Js) Apply(SiteSettings settings)
    {
        var discarded = (settings.DraftCss, settings.DraftJs);
        settings.DiscardDraftAssets();
        return discarded;
    }
}

/// <summary>A site with no revision row gets one baseline from the current draft.</summary>
public static class SiteRevisionBaseline
{
    public static bool ShouldRecord(int existingRevisionCount) => existingRevisionCount == 0;
}
