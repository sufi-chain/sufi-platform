namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;

/// <summary>
/// Picks the text shown for a KB category in pickers (sufi-chain#457).
/// The menu tree returns the localized label; when no text row exists for the culture it can
/// still be the stored <c>SeededMenu:</c> key, which must never reach the user.
/// </summary>
public static class KnowledgeBaseCategoryLabels
{
    public static string Resolve(string? displayName, string? slug, string? name = null)
    {
        if (!string.IsNullOrWhiteSpace(displayName) && !LooksLikeKey(displayName))
        {
            return displayName.Trim();
        }

        if (!string.IsNullOrWhiteSpace(slug))
        {
            return Humanize(slug);
        }

        return !string.IsNullOrWhiteSpace(name) && !LooksLikeKey(name) ? name.Trim() : string.Empty;
    }

    /// <summary>
    /// The business-text editor's unbound placeholders (sufi-platform <c>BusinessTextEditorStorage</c>). A label stored
    /// as one of these was never filled in and must not be shown or prefilled (sufi-chain#457: Edit showed
    /// <c>_literalDisplayName</c>).
    /// </summary>
    public static bool IsEditorPlaceholder(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var trimmed = value.Trim();
        return trimmed is "_literalDisplayName" or "_localizationKey" or "_localizationResourceName";
    }

    /// <summary>
    /// The text to prefill when editing a category label: the stored label, or when that is an unbound placeholder,
    /// the translation for <paramref name="cultureName"/> (or any filled translation), then the readable tree label.
    /// </summary>
    public static string ResolveEditable(
        string? storedDisplayName,
        IReadOnlyDictionary<string, string>? displayNames,
        string? cultureName,
        string? treeDisplayName,
        string? slug)
    {
        if (!string.IsNullOrWhiteSpace(storedDisplayName) && !IsEditorPlaceholder(storedDisplayName))
        {
            return storedDisplayName.Trim();
        }

        if (displayNames != null && displayNames.Count > 0)
        {
            foreach (var candidate in CultureCandidates(cultureName))
            {
                if (displayNames.TryGetValue(candidate, out var value) && IsUsableText(value))
                {
                    return value.Trim();
                }
            }

            var any = displayNames.Values.FirstOrDefault(IsUsableText);
            if (any != null)
            {
                return any.Trim();
            }
        }

        return IsEditorPlaceholder(treeDisplayName) ? Resolve(null, slug) : Resolve(treeDisplayName, slug);
    }

    private static bool IsUsableText(string? value) =>
        !string.IsNullOrWhiteSpace(value) && !IsEditorPlaceholder(value) && !LooksLikeKey(value);

    private static IEnumerable<string> CultureCandidates(string? cultureName)
    {
        if (string.IsNullOrWhiteSpace(cultureName))
        {
            yield break;
        }

        yield return cultureName;
        var dash = cultureName.IndexOf('-');
        if (dash > 0)
        {
            yield return cultureName[..dash];
        }
    }

    public static bool LooksLikeKey(string value)
    {
        var trimmed = value.Trim();
        return IsEditorPlaceholder(trimmed)
               || trimmed.StartsWith("SeededMenu:", StringComparison.Ordinal)
               || trimmed.StartsWith("Menu:", StringComparison.Ordinal)
               || (trimmed.Contains(':') && !trimmed.Contains(' ') && trimmed.EndsWith(":DisplayName", StringComparison.Ordinal));
    }

    private static string Humanize(string slug)
    {
        var words = slug.Trim().Replace('_', '-').Split('-', StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', words.Select(w => w.Length == 0 ? w : char.ToUpperInvariant(w[0]) + w[1..]));
    }
}