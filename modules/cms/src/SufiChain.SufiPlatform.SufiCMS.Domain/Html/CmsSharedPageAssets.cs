namespace SufiChain.SufiPlatform.SufiCMS.Html;

/// <summary>
/// Copies a page stylesheet onto another culture without rewriting it.
/// <c>@font-face</c>, <c>font</c>, <c>font-family</c>, <c>direction</c>, writing mode,
/// and physical <c>left</c>/<c>right</c> stay in the copy as authored.
/// This method does not sanitize CSS and does not flip declarations for RTL or LTR.
/// A direction exception belongs in the authored sheet (<c>:dir()</c> or <c>[lang]</c>).
/// </summary>
public static class CmsSharedPageAssets
{
    /// <summary>
    /// Stylesheet for another language after <paramref name="editedCss"/> is saved.
    /// The result is <paramref name="editedCss"/> itself. <paramref name="otherCultureCss"/> is not a filter.
    /// Whitespace-only input is an empty sheet.
    /// </summary>
    public static string? Share(string? editedCss, string? otherCultureCss)
    {
        _ = otherCultureCss;
        return string.IsNullOrWhiteSpace(editedCss) ? null : editedCss;
    }

    /// <summary>True when copying <paramref name="editedCss"/> would replace the other language's stylesheet.</summary>
    public static bool ChangesOtherCulture(string? editedCss, string? otherCultureCss)
    {
        return !string.Equals(Share(editedCss, otherCultureCss) ?? string.Empty, otherCultureCss ?? string.Empty, StringComparison.Ordinal);
    }
}
