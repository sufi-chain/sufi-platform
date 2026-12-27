using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Pages.Articles;

/// <summary>Resolves KB article language filter labels from project metadata or the ABP language list.</summary>
public static class ArticleListLanguageLabels
{
    public static string Resolve(
        string code,
        string? projectDisplayName,
        IReadOnlyList<LanguageInfo> languages)
    {
        if (!string.IsNullOrWhiteSpace(projectDisplayName)
            && !string.Equals(projectDisplayName.Trim(), code, StringComparison.OrdinalIgnoreCase))
        {
            return projectDisplayName.Trim();
        }

        var fromAbp = languages.FirstOrDefault(language =>
            string.Equals(language.CultureName, code, StringComparison.OrdinalIgnoreCase)
            || string.Equals(language.UiCultureName, code, StringComparison.OrdinalIgnoreCase));
        return !string.IsNullOrWhiteSpace(fromAbp?.DisplayName) ? fromAbp.DisplayName : code;
    }
}
