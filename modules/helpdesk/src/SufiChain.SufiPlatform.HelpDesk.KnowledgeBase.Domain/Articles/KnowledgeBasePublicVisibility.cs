using SufiChain.SufiPlatform.HelpDesk.Projects;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;

/// <summary>
/// Single rule for anonymous knowledge-base reads and visitor-assistant metadata.
/// An article is visible only when the project is active and public, the article is published
/// with public visibility, and the language is one the project offers.
/// Editor counts use <see cref="WouldBeArticlePubliclyVisible"/>, which ignores the project flag and active state.
/// </summary>
public static class KnowledgeBasePublicVisibility
{
    public static bool IsProjectPubliclyVisible(HelpDeskProject? project)
    {
        return project != null && project.IsPublicKnowledgeBase();
    }

    public static bool IsArticlePubliclyVisible(HelpDeskProject? project, KBArticle? article, string? languageCode)
    {
        if (!IsProjectPubliclyVisible(project))
        {
            return false;
        }

        return WouldBeArticlePubliclyVisible(project, article, languageCode);
    }

    /// <summary>
    /// Published, public, and in an offered language. Ignores whether the project is active or marked public.
    /// </summary>
    public static bool WouldBeArticlePubliclyVisible(HelpDeskProject? project, KBArticle? article, string? languageCode)
    {
        if (project == null || article == null)
        {
            return false;
        }

        if (article.Status != ArticleStatus.Published || article.Visibility != ArticleVisibility.Public)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(languageCode))
        {
            return article.Translations.Any(translation => OffersLanguage(project, translation.LanguageCode));
        }

        return OffersLanguage(project, languageCode) && article.FindTranslation(languageCode) != null;
    }

    public static bool OffersLanguage(HelpDeskProject project, string? languageCode)
    {
        return KnowledgeBaseOfferedLanguages.Offers(
            project.GetLanguages().Select(language => language.LanguageCode),
            project.GetDefaultLanguage(),
            languageCode);
    }

    public static IReadOnlyList<HelpDeskProjectLanguageDto> OfferedLanguages(HelpDeskProject project)
    {
        var languages = project.GetLanguages()
            .Where(language => !string.IsNullOrWhiteSpace(language.LanguageCode))
            .ToList();

        if (languages.Count > 0)
        {
            return languages;
        }

        return
        [
            new HelpDeskProjectLanguageDto
            {
                LanguageCode = project.GetDefaultLanguage(),
                DisplayName = project.GetDefaultLanguage()
            }
        ];
    }
}
