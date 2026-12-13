using System.Diagnostics;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// Per-message hooshvare request context carried in chat message <c>MetadataJson</c>.
/// Host UIs attach module-specific keys (e.g. <c>calendarId</c>) on every user send so the
/// runtime can re-anchor live data each turn — the same freshness model as per-turn clock tools.
/// </summary>
public static class HooshvareRequestContextMetadata
{
    public const string HooshvareContextKey = "hooshvareContext";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    /// <summary>
    /// Builds message metadata JSON with a <c>hooshvareContext</c> object for the given key/value pairs.
    /// </summary>
    public static string BuildJson(IReadOnlyDictionary<string, string> contextValues)
    {
        return JsonSerializer.Serialize(
            new HooshvareRequestMetadataEnvelope
            {
                HooshvareContext = ToContextObject(contextValues)
            },
            SerializerOptions);
    }

    /// <summary>
    /// Merges or replaces <c>hooshvareContext</c> inside existing chat message metadata (voice, location, etc.).
    /// </summary>
    public static string Merge(string? existingMetadataJson, IReadOnlyDictionary<string, string> contextValues)
    {
        return MergeContexts(existingMetadataJson, contextValues);
    }

    /// <summary>
    /// Merges <c>hooshvareContext</c> values from multiple metadata sources, where later sources override
    /// earlier sources, while preserving non-hooshvare metadata from the first valid JSON object.
    /// </summary>
    public static string? MergeMetadata(string? baseMetadataJson, params string?[] overrideMetadataJsons)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in TryParseContext(baseMetadataJson))
        {
            values[pair.Key] = pair.Value;
        }

        foreach (var metadataJson in overrideMetadataJsons)
        {
            foreach (var pair in TryParseContext(metadataJson))
            {
                values[pair.Key] = pair.Value;
            }
        }

        if (values.Count == 0)
        {
            return FirstNonWhiteSpace(overrideMetadataJsons) ?? baseMetadataJson;
        }

        return MergeContexts(baseMetadataJson ?? FirstNonWhiteSpace(overrideMetadataJsons), values);
    }

    /// <summary>
    /// Reads flat string values from <c>hooshvareContext</c> for injection into the hooshvare runtime prompt.
    /// </summary>
    public static IReadOnlyDictionary<string, string> TryParseContext(string? metadataJson)
    {
        var envelope = TryParseEnvelope(metadataJson);
        if (envelope?.HooshvareContext == null)
        {
            return new Dictionary<string, string>();
        }

        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var property in envelope.HooshvareContext.Value.EnumerateObject())
        {
            var value = property.Value.ValueKind switch
            {
                JsonValueKind.String => property.Value.GetString(),
                JsonValueKind.Number => property.Value.GetRawText(),
                JsonValueKind.True => "true",
                JsonValueKind.False => "false",
                _ => property.Value.GetRawText()
            };

            if (!string.IsNullOrWhiteSpace(value))
            {
                result[property.Name] = value.Trim();
            }
        }

        return result;
    }

    private static HooshvareRequestMetadataEnvelope? TryParseEnvelope(string? metadataJson)
    {
        if (string.IsNullOrWhiteSpace(metadataJson))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<HooshvareRequestMetadataEnvelope>(metadataJson, SerializerOptions);
        }
        catch (JsonException ex)
        {
            Trace.TraceWarning("Invalid hooshvare request metadata JSON ignored: {0}", ex.Message);
            return null;
        }
    }

    private static string MergeContexts(string? existingMetadataJson, IReadOnlyDictionary<string, string> contextValues)
    {
        using var output = new MemoryStream();
        using (var writer = new Utf8JsonWriter(output, new JsonWriterOptions
        {
            Encoder = SerializerOptions.Encoder
        }))
        {
            writer.WriteStartObject();

            CopyNonContextProperties(existingMetadataJson, writer);

            writer.WritePropertyName(HooshvareContextKey);
            ToContextObject(contextValues).WriteTo(writer);
            writer.WriteEndObject();
        }

        return System.Text.Encoding.UTF8.GetString(output.ToArray());
    }

    private static void CopyNonContextProperties(string? metadataJson, Utf8JsonWriter writer)
    {
        if (string.IsNullOrWhiteSpace(metadataJson))
        {
            return;
        }

        try
        {
            using var document = JsonDocument.Parse(metadataJson);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return;
            }

            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (string.Equals(property.Name, HooshvareContextKey, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                property.WriteTo(writer);
            }
        }
        catch (JsonException ex)
        {
            Trace.TraceWarning("Invalid hooshvare metadata JSON ignored while copying properties: {0}", ex.Message);
        }
    }

    private static string? FirstNonWhiteSpace(IEnumerable<string?> values)
    {
        return values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
    }

    private static JsonElement ToContextObject(IReadOnlyDictionary<string, string> contextValues)
    {
        var payload = contextValues
            .Where(pair => !string.IsNullOrWhiteSpace(pair.Key) && !string.IsNullOrWhiteSpace(pair.Value))
            .ToDictionary(pair => pair.Key, pair => pair.Value.Trim(), StringComparer.OrdinalIgnoreCase);

        using var document = JsonDocument.Parse(JsonSerializer.Serialize(payload, SerializerOptions));
        return document.RootElement.Clone();
    }

    private sealed class HooshvareRequestMetadataEnvelope
    {
        [JsonPropertyName(HooshvareContextKey)]
        public JsonElement? HooshvareContext { get; set; }
    }
}
