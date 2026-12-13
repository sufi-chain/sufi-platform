namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Pages.Articles;

/// <summary>
/// The article list reads its keyword when a load starts. Text typed while that load is in flight
/// has to be applied again, and a column filter still wins over the search box.
/// </summary>
public static class ArticleListSearchGate
{
    public static string? Keyword(string? columnFilter, string? typed)
    {
        return columnFilter ?? Normalize(typed);
    }

    public static bool Stale(string? keywordUsed, string? columnFilter, string? typed)
    {
        return !string.Equals(keywordUsed, Keyword(columnFilter, typed), StringComparison.Ordinal);
    }

    private static string? Normalize(string? keyword)
    {
        return string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
    }
}
