namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Pages.Articles;

/// <summary>
/// A language with no translation stays selected and starts empty.
/// The loaded article falls back to another language, so the editor must not copy that language back.
/// </summary>
public static class ArticleLanguageSwitch
{
    public static ArticleLanguageView Resolve(
        string requestedLanguage,
        string loadedLanguage,
        string title,
        string slug,
        string content)
    {
        if (string.Equals(requestedLanguage, loadedLanguage, StringComparison.OrdinalIgnoreCase))
        {
            return new ArticleLanguageView(loadedLanguage, title, slug, content, IsNew: false);
        }

        return new ArticleLanguageView(requestedLanguage, string.Empty, string.Empty, string.Empty, IsNew: true);
    }
}

public readonly record struct ArticleLanguageView(
    string LanguageCode,
    string Title,
    string Slug,
    string Content,
    bool IsNew);
