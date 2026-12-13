using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Localization;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// Multi-culture shortcut prompts stored in <see cref="HooshvareDefinition.ShortcutPromptsJson"/>.
/// </summary>
public class HooshvareShortcutPromptsDocument
{
    public const int CurrentVersion = 2;
    public const string SupportedCultures = "en,fa,ar,es";

    [JsonPropertyName("version")]
    public int Version { get; set; } = 1;

    [JsonPropertyName("resourceName")]
    public string? ResourceName { get; set; }

    [JsonPropertyName("defaultCulture")]
    public string DefaultCulture { get; set; } = "en";

    [JsonPropertyName("keys")]
    public List<string> Keys { get; set; } = [];

    [JsonPropertyName("cultures")]
    public Dictionary<string, List<string>> Cultures { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    public static string Serialize(HooshvareShortcutPromptsDocument document)
    {
        return JsonSerializer.Serialize(document, SerializerOptions);
    }

    public static HooshvareShortcutPromptsDocument? TryParse(string? shortcutPromptsJson)
    {
        if (string.IsNullOrWhiteSpace(shortcutPromptsJson))
        {
            return null;
        }

        try
        {
            var document = JsonSerializer.Deserialize<HooshvareShortcutPromptsDocument>(shortcutPromptsJson, SerializerOptions);
            if (document == null)
            {
                return null;
            }

            if (document.Version >= CurrentVersion && document.Keys.Count > 0)
            {
                return document;
            }

            return document.Cultures.Count > 0 ? document : null;
        }
        catch (JsonException)
        {
            // Backward compatibility: legacy flat string array.
            try
            {
                var legacy = JsonSerializer.Deserialize<List<string>>(shortcutPromptsJson, SerializerOptions);
                if (legacy == null || legacy.Count == 0)
                {
                    return null;
                }

                return new HooshvareShortcutPromptsDocument
                {
                    DefaultCulture = "en",
                    Cultures = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["en"] = legacy.Where(item => !string.IsNullOrWhiteSpace(item)).ToList()
                    }
                };
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }

    public static IReadOnlyList<string> Resolve(
        string? shortcutPromptsJson,
        string? culture = null,
        IStringLocalizerFactory? localizerFactory = null)
    {
        var document = TryParse(shortcutPromptsJson);
        if (document == null)
        {
            return Array.Empty<string>();
        }

        if (localizerFactory != null)
        {
            return document.ResolveWithLocalizer(localizerFactory, culture);
        }

        return document.Resolve(culture);
    }

    public IReadOnlyList<string> ResolveWithLocalizer(
        IStringLocalizerFactory localizerFactory,
        string? culture = null)
    {
        if (localizerFactory == null)
        {
            throw new ArgumentNullException(nameof(localizerFactory));
        }

        if (Version >= CurrentVersion && Keys.Count > 0 && !string.IsNullOrWhiteSpace(ResourceName))
        {
            var normalizedCulture = NormalizeCulture(culture)
                                    ?? NormalizeCulture(DefaultCulture)
                                    ?? "fa";

            using (CultureHelper.Use(normalizedCulture))
            {
                var localizer = localizerFactory.CreateByResourceNameOrNull(ResourceName);
                if (localizer != null)
                {
                    return Keys
                        .Select(key => localizer[key].Value)
                        .Where(value => !string.IsNullOrWhiteSpace(value))
                        .Select(value => value.Trim())
                        .Distinct(StringComparer.Ordinal)
                        .ToList();
                }
            }
        }

        return Resolve(culture);
    }

    public IReadOnlyList<string> Resolve(string? culture = null)
    {
        if (Cultures.Count == 0)
        {
            return Array.Empty<string>();
        }

        var normalizedCulture = NormalizeCulture(culture);
        if (!string.IsNullOrWhiteSpace(normalizedCulture)
            && Cultures.TryGetValue(normalizedCulture, out var exact)
            && exact.Count > 0)
        {
            return exact;
        }

        var defaultCulture = NormalizeCulture(DefaultCulture);
        if (!string.IsNullOrWhiteSpace(defaultCulture)
            && Cultures.TryGetValue(defaultCulture, out var defaults)
            && defaults.Count > 0)
        {
            return defaults;
        }

        if (Cultures.TryGetValue("en", out var english) && english.Count > 0)
        {
            return english;
        }

        return Cultures.Values.FirstOrDefault(items => items.Count > 0) ?? [];
    }

    private static string? NormalizeCulture(string? culture)
    {
        if (string.IsNullOrWhiteSpace(culture))
        {
            return null;
        }

        return culture.Trim().Split('-', '_')[0].ToLowerInvariant();
    }
}
