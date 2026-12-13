namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;

/// <summary>
/// Languages a project offers to visitors. An empty list falls back to the project default.
/// </summary>
public static class KnowledgeBaseOfferedLanguages
{
    public static bool Offers(IEnumerable<string?>? languageCodes, string? defaultLanguage, string? languageCode)
    {
        if (string.IsNullOrWhiteSpace(languageCode))
        {
            return false;
        }

        var offered = (languageCodes ?? [])
            .Where(code => !string.IsNullOrWhiteSpace(code))
            .Select(code => code!)
            .ToList();
        if (offered.Count == 0 && !string.IsNullOrWhiteSpace(defaultLanguage))
        {
            offered.Add(defaultLanguage);
        }

        return offered.Any(code => string.Equals(code, languageCode, StringComparison.OrdinalIgnoreCase));
    }
}
