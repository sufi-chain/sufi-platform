using System.Text.Json;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiWorks.Projects;

public static class HelpDeskProjectLanguageExtensions
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static string GetDefaultLanguage(this HelpDeskProject project)
    {
        Check.NotNull(project, nameof(project));

        return string.IsNullOrWhiteSpace(project.DefaultLanguage) ? "en" : project.DefaultLanguage;
    }

    public static void SetDefaultLanguage(this HelpDeskProject project, string languageCode)
    {
        Check.NotNull(project, nameof(project));
        project.SetDefaultLanguage(languageCode);
    }

    public static List<HelpDeskProjectLanguageDto> GetLanguages(this HelpDeskProject project)
    {
        Check.NotNull(project, nameof(project));

        if (string.IsNullOrWhiteSpace(project.LanguagesJson))
        {
            return [];
        }

        return JsonSerializer.Deserialize<List<HelpDeskProjectLanguageDto>>(project.LanguagesJson, SerializerOptions) ?? [];
    }

    public static void SetLanguages(this HelpDeskProject project, IEnumerable<HelpDeskProjectLanguageDto> languages)
    {
        Check.NotNull(project, nameof(project));
        Check.NotNull(languages, nameof(languages));

        project.SetLanguagesJson(JsonSerializer.Serialize(languages.ToList(), SerializerOptions));
    }

    public static void AddLanguage(this HelpDeskProject project, HelpDeskProjectLanguageDto language)
    {
        Check.NotNull(project, nameof(project));
        Check.NotNull(language, nameof(language));

        var languages = project.GetLanguages();
        languages.Add(language);
        project.SetLanguages(languages);

        if (languages.Count == 1)
        {
            project.SetDefaultLanguage(language.LanguageCode);
        }
    }

    public static void RemoveLanguage(this HelpDeskProject project, string languageCode)
    {
        Check.NotNull(project, nameof(project));
        languageCode = languageCode.Trim();

        var languages = project.GetLanguages()
            .Where(x => !string.Equals(x.LanguageCode, languageCode, StringComparison.OrdinalIgnoreCase))
            .ToList();

        project.SetLanguages(languages);
    }
}
