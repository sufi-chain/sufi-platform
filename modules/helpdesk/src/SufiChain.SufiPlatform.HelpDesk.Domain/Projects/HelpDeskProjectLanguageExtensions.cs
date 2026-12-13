using System.Text.Json;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using Volo.Abp;

namespace SufiChain.SufiPlatform.HelpDesk.Projects;

public static class HelpDeskProjectLanguageExtensions
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static string GetDefaultLanguage(this HelpDeskProject project)
    {
        Check.NotNull(project, nameof(project));

        if (project.ExtraProperties.TryGetValue(HelpDeskConsts.ProjectDefaultLanguagePropertyName, out var value)
            && value != null
            && !string.IsNullOrWhiteSpace(value.ToString()))
        {
            return value.ToString()!;
        }

        return "en";
    }

    public static void SetDefaultLanguage(this HelpDeskProject project, string languageCode)
    {
        Check.NotNull(project, nameof(project));
        project.ExtraProperties[HelpDeskConsts.ProjectDefaultLanguagePropertyName] =
            Check.NotNullOrWhiteSpace(languageCode, nameof(languageCode), HelpDeskConsts.MaxLanguageCodeLength)
                .Trim()
                .ToLowerInvariant();
    }

    public static List<HelpDeskProjectLanguageDto> GetLanguages(this HelpDeskProject project)
    {
        Check.NotNull(project, nameof(project));

        if (!project.ExtraProperties.TryGetValue(HelpDeskConsts.ProjectLanguagesPropertyName, out var raw)
            || raw == null)
        {
            return [];
        }

        return raw switch
        {
            string json when !string.IsNullOrWhiteSpace(json) =>
                JsonSerializer.Deserialize<List<HelpDeskProjectLanguageDto>>(json, SerializerOptions) ?? [],
            List<HelpDeskProjectLanguageDto> languages => languages,
            JsonElement element =>
                JsonSerializer.Deserialize<List<HelpDeskProjectLanguageDto>>(element.GetRawText(), SerializerOptions) ?? [],
            _ => []
        };
    }

    public static void SetLanguages(this HelpDeskProject project, IEnumerable<HelpDeskProjectLanguageDto> languages)
    {
        Check.NotNull(project, nameof(project));
        Check.NotNull(languages, nameof(languages));

        project.ExtraProperties[HelpDeskConsts.ProjectLanguagesPropertyName] =
            JsonSerializer.Serialize(languages.ToList(), SerializerOptions);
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
